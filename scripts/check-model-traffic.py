#!/usr/bin/env python3
"""Every model request goes through the one sender, so the count of them is a fact rather than a list.

The demo's central claim is that a task recorded once runs again without a model. The evidence for it is
`ModelTraffic.Sent`, and a counter kept at the call sites would only be as good as the author's list of call sites: a
slot filled somewhere new, a fallback added next month, and the count stays at zero while a model was asked. So the
send lives in one method - `ModelPost.Send` - and this check refuses a second one.

What it refuses: a file that names a model endpoint ("/chat/completions") and also sends a request itself. Building the
request is allowed and is what the three model paths do; sending it is the act that is counted, and it belongs to the
one sender.

BLIND SPOT: this is a text scan. A model request sent through some other shape - a WebSocket, a client library, a
helper that hides both the URL and the send in another file - is not seen here. It assumes a model request in this
repository is an HttpRequestMessage to a "/chat/completions" address, sent with .Send( or .SendAsync(.
"""
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SENDER = os.path.join("src", "Dastur.Core", "Model", "ModelTraffic.cs")
SENDS = (".Send(", ".SendAsync(")

problems: list[str] = []
examined = 0
model_files = 0

for base, dirs, files in os.walk(os.path.join(ROOT, "src")):
    dirs[:] = [d for d in dirs if d not in ("bin", "obj")]
    for name in files:
        if not name.endswith(".cs"):
            continue
        path = os.path.join(base, name)
        relative = os.path.relpath(path, ROOT)
        examined += 1
        with open(path, encoding="utf-8") as handle:
            text = handle.read()
        if "/chat/completions" not in text:
            continue
        model_files += 1
        if os.path.normpath(relative) == os.path.normpath(SENDER):
            continue
        for line_no, line in enumerate(text.splitlines(), start=1):
            code = line.split("//", 1)[0]
            # The one sender is allowed to send; that is the whole point of it. Everything else is a second one.
            if "ModelPost.Send(" in code or "ModelPost.SendAsync(" in code:
                continue
            if any(send in code for send in SENDS):
                problems.append(
                    f"{relative}: line {line_no} sends a model request itself - every model request goes through "
                    f"ModelPost.Send so that the number of them can be counted; a second sender is a count that is "
                    f"wrong in exactly the case it exists for")

if examined == 0:
    print("check-model-traffic: read no source file at all, so this check proves nothing")
    sys.exit(1)

if model_files == 0:
    print("check-model-traffic: found no file that names a model endpoint, so this check examined nothing it is about")
    sys.exit(1)

if problems:
    for problem in problems:
        print(f"check-model-traffic: {problem}", file=sys.stderr)
    sys.exit(1)

print(f"check-model-traffic: read {examined} source file(s), found {model_files} that name a model endpoint, and none of them sends a request itself")
print("BLIND SPOT: it reads for a \"/chat/completions\" address and .Send(/.SendAsync(; a request sent some other way is not seen")
