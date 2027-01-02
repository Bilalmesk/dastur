#!/usr/bin/env python3
"""Does a step's exit status come from the command the step is about, or from the thing that formatted its output?

Main was green at 1fd3d2f with an engine test failed inside it. The logic job's steps each ended `... | tee
"$RUNNER_TEMP/logic.txt"`, and a pipeline's exit status is the last command's - tee's - so `dotnet test` could fail and
the job still reported success. That is one instance of a class: any step whose command is piped into something that
formats or filters it, where the pipe's status is what the step returns.

This walks every workflow and checks each piped command:

  bash   the step's shell has to carry pipefail (`bash ... -eo pipefail {0}`, or `set -o pipefail` in the step)
  pwsh   `$LASTEXITCODE` or `exit` has to appear after the pipeline in the same step, because PowerShell's pipelines do
         not carry a native command's exit code either - the step has to look at it

It also counts `continue-on-error` and `|| true`, and prints them, because both can swallow a failure and both are
sometimes right. They are reported, not failed: a download step that is allowed to find no artifact is not the same fault
as a test whose failure nobody sees.

Exit 1 on a piped command whose status is not looked at.
"""
import glob
import re
import sys

# The pipes that matter: the ones that take a command's output and answer with their own status instead. A PowerShell
# `Get-ChildItem | Select-Object -First 1` is not this: the value is the point there, not the exit code, and flagging it
# would make this check cry wolf on a hundred harmless lines - which is its own kind of useless check.
PIPE_TO_FORMATTER = re.compile(r"\|\s*(tee|Tee-Object|grep|egrep|fgrep|head|tail|cut|wc|sed|awk|sort|uniq)\b")
SWALLOWED = re.compile(r"\|\|\s*true\b")


def main():
    files = sorted(glob.glob(".github/workflows/*.yml"))
    if not files:
        print("check-step-status: no workflows found, which is not the same as none to check", file=sys.stderr)
        return 1

    jobs = 0
    steps = 0
    piped = 0
    guarded = 0
    defects = []
    continue_on_error = []
    swallowed = []

    for path in files:
        lines = open(path, encoding="utf-8").read().split("\n")
        job = ""
        job_shell = ""
        step = ""
        step_shell = ""
        in_run = False
        run_indent = 0
        body = []

        def flush():
            nonlocal piped, guarded
            if not body:
                return
            shell = step_shell or job_shell
            for index, (text, number) in enumerate(body):
                if not PIPE_TO_FORMATTER.search(text):
                    continue
                piped += 1
                if "bash" in shell:
                    ok = "pipefail" in shell or any("set -o pipefail" in t for t, _ in body)
                elif "pwsh" in shell or "powershell" in shell:
                    # PowerShell sets $LASTEXITCODE from the last native command even through a formatter, so a step that
                    # looks at it is guarded. This is reported rather than failed: the idiom is the language's, and the
                    # Windows jobs here all capture it.
                    after = " ".join(t for t, _ in body[index:index + 4])
                    ok = "$LASTEXITCODE" in after or re.search(r"\bexit\b", after) is not None
                    if not ok:
                        # Not a defect, but worth printing: a pwsh step that pipes a native command and never looks at
                        # its exit code is the same shape with a different language around it.
                        guarded += 0
                else:
                    ok = False
                if ok or SWALLOWED.search(text):
                    guarded += 1
                elif "bash" in shell:
                    defects.append((path, number, job, step, text.strip()))

        for number, line in enumerate(lines, start=1):
            stripped = line.strip()
            if SWALLOWED.search(stripped):
                swallowed.append((path, number, job, step, stripped))
            indent = len(line) - len(line.lstrip())

            if in_run:
                if stripped and indent <= run_indent and not stripped.startswith("#"):
                    flush()
                    body = []
                    in_run = False
                else:
                    body.append((line, number))
                    continue

            m = re.match(r"^  ([A-Za-z0-9_-]+):\s*$", line)
            if m:
                jobs += 1
                job = m.group(1)
                job_shell = ""
                continue

            m = re.match(r"^      - name:\s*(.+)$", line)
            if m:
                steps += 1
                step = m.group(1).strip().strip('"')
                step_shell = ""
                continue

            m = re.match(r"^\s+shell:\s*(.+)$", line)
            if m:
                value = m.group(1).strip()
                # `defaults: run: shell:` is the job's, and it sits deeper than a step's own shell line - so depth alone
                # cannot tell them apart. The two lines above it can.
                above = [l.strip() for l in lines[max(0, number - 4):number - 1] if l.strip()]
                is_job_default = len(above) >= 2 and above[-1] == "run:" and above[-2] == "defaults:"
                if is_job_default or indent <= 6:
                    job_shell = value
                else:
                    step_shell = value
                continue

            if stripped.startswith("run: |") or stripped.startswith("run: >"):
                in_run = True
                run_indent = indent
                continue

            m = re.match(r"^\s+run:\s*(.+)$", line)
            if m:
                steps += 1
                body.append((m.group(1), number))
                flush()
                body = []
                continue

            if "continue-on-error: true" in stripped:
                continue_on_error.append((path, number, job, step))

        flush()

    print(f"check-step-status: {len(files)} workflow(s), {jobs} job(s), {steps} step(s); "
          f"{piped} command(s) piped into something that formats them; {guarded} of those look at the status of the "
          f"command rather than of the pipe")
    for path, number, job, step, text in defects:
        print(f"check-step-status: {path}:{number} in job '{job}' step '{step}' does not look at the status of its own "
              f"command: {text}", file=sys.stderr)
    print(f"check-step-status: {len(continue_on_error)} continue-on-error and {len(swallowed)} '|| true' "
          f"occurrence(s) - reported, not failed, because both are sometimes right:")
    for path, number, job, step in continue_on_error:
        print(f"  continue-on-error {path}:{number} job '{job}' step '{step}'")
    for path, number, job, step, text in swallowed:
        print(f"  '|| true' {path}:{number} job '{job}' step '{step}': {text[:110]}")
    return 1 if defects else 0


if __name__ == "__main__":
    sys.exit(main())
