# Prebeta 1.5.24 implementation snapshots

The complete Windows client is distributed as the signed GitHub Release ZIP.
These are the owned capture, message and moderation implementation snapshots,
not a standalone engine build. Message dependencies and native providers refer
to modules in the shipped client. Runtime account/session values, signing keys,
audio encryption keys and media are not included here.

Capture uses the existing in-process encoder and owned-window/process-audio
scope. F12 toggles recording. The view draws a single native tween on a thin
rainbow outline, pauses it on focus loss and releases it on unmount. It has no
floating stop/timer control; stop remains available in Captures. The recorder
sets WindowRecordingSource.IsBorderRequired to false through the normal API.
Windows retains control of platform consent, support and other capture sessions.

Message wrappers retain the native Party tree and navigation. Scoped providers
prevent the in-experience style-context failure. Chat visibility is independent
of the message-request events endpoint; blocked/self cases remain excluded and
the backend authorizes requests. A missing request API does not hide native chats.

Moderation uses an in-client presentation and server status/acknowledgement.
Countdown display uses a monotonic clock anchored to server time. Reactivation
requires a fresh server response; permanent moderation exposes logout only.
Server-side enforcement and message requests require the compatible VPS backend.
This release does not deploy or restart that backend.

Validation includes the exact public 1.5.23 package upgrading to sequence 22,
separate synthetic data preservation, complete hashes and signed handoff checks.
Recorder tests use a synthetic image source; they do not capture a user's window
or audio. The actual visual border appearance is a separate manual check.
