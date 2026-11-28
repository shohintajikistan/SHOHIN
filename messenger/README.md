# SHOHIN Messenger

Private Android messenger for a closed community of up to 200 invited users.

## Goals

- Android APK as the only client platform for the first release.
- Invite-only accounts managed by an administrator.
- Private one-to-one chats and group chats.
- Text messages, photos, files, and voice messages.
- Online/last-seen presence and message delivery/read states.
- Push notifications where supported.
- Keep recurring infrastructure costs as close to zero as practical.

## Initial architecture

- **Android client:** Kotlin + Jetpack Compose.
- **Phone-hosted server:** Termux on a dedicated Android phone, running a small Node.js service.
- **Realtime transport:** WebSocket over HTTPS.
- **Database:** SQLite for the first prototype; evaluate PostgreSQL only if measured load or multi-process needs justify it.
- **Media:** files stored on the server phone, with size limits and an explicit storage quota.
- **Remote access:** Cloudflare Tunnel may provide a free ingress path, subject to its current terms and connectivity constraints.
- **Push:** Firebase Cloud Messaging, subject to device/vendor delivery behavior.

## Important operational limits

A phone-hosted server is suitable for prototyping and a small pilot, but it is not a guaranteed 24/7 production host. Android may stop background processes, mobile networks may use CGNAT, and power/network interruptions can make the service unavailable. Keep the phone on power, disable battery optimization for the server process, configure boot startup, monitor uptime, and make regular encrypted backups to a separate location. Never expose an unauthenticated database or admin endpoint to the internet.

## Security baseline

- Invite-only account creation; no paid SMS verification in the first version.
- Passwords stored only as strong salted hashes (Argon2id or scrypt).
- HTTPS/WSS for all remote traffic.
- Authorization checks on every chat and media request.
- Rate limits, upload limits, and admin audit events.
- Do not claim end-to-end encryption until it is implemented and independently reviewed. Transport encryption alone is not end-to-end encryption.

## Milestones

1. Confirm server phone model, Android version, RAM, storage, and network type.
2. Build a local server prototype in Termux and verify it survives normal idle use.
3. Add invite-based accounts and persistent message storage.
4. Build the Android APK: sign-in, chat list, one-to-one chat, and groups.
5. Add media, voice messages, delivery/read states, and notifications.
6. Expose the service securely and test from a second city/network.
7. Load-test with simulated concurrent connections and then pilot with 5, 20, and up to 200 invited users.

## Cost policy

Use free/open-source software and free tiers only. The target is no monthly hosting subscription; internet/mobile data, optional domain/SMS, and off-device backup may still cost money. Free-tier availability and limits can change, so verify them before depending on a provider.

## Current status

Project plan only. No server or Android app has been deployed from this directory yet.
