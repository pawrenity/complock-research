## Complock "Research"

### THIS REPO IS BASED ON THE OLDER CLOSED SOURCE V3
### V4 IS OPEN SOURCE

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

## Funny Things

This is like 1000% vibecoded its fucking hilarious

some silly examples:

- [`Web.cs#L82-L87`](decompilation/CompLock/Web.cs#L82-L87) - The installer scrapes pack data DIRECTLY FROM THE SITES HTML instead of being served over API (????)

- [`Managers.cs:184-189`](decompilation/CompLock/Managers.cs#L184-189) - The installer directly writes to Grimoire's database file and labels itself as non NSFW 

- [`Steam.cs:355`](decompilation/CompLock/Steam.cs#L355) - If it can't check if the game is running or not, it decides it is.

there are countless fucking examples of this shit its geniunely so gemmy....