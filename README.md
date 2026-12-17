## Complock "Research"

Complock is a deadlock third party app designed to install and update performance related mods for deadlock (duh). It can locate the game automatically through steam, download mod packages from `deadlockconfig.com` and update the game's configuration files. There is no evidence to suggest it is malicious in any way. 

## Decompilation

The `decompilation/` directory contains a reconstruction of the code extracted from `CompLock.exe`.

What it shows:

- Locates the Deadlock installation through Steam.
- Connects to `deadlockconfig.com` for mod information and downloads.
- Installs and updates `.vpk` mod files.
- Modifies Deadlock’s `gameinfo.gi` and optional video settings.
- Creates backups of certain files before replacing them.
- Checks whether Deadlock is running before making changes.
- Stores its settings and logs under the current user’s profile.

Why care?

It does nothing man. This shit is safe 