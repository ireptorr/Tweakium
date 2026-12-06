# Security policy

## Reporting a vulnerability

Please report security problems privately, not in a public issue:

- on GitHub, **Security** tab › **Report a vulnerability**;
- if you don't see that button, open an issue titled "Security contact" **without any detail**, and the maintainer will get back to you.

Say what you found, on which version of Tweakium and Windows, and how to reproduce it. You will get an answer within a few days.

## Supported versions

Only the latest release gets fixes. Tweakium updates itself: the banner at the top of the app offers each new version.

## How Tweakium protects your PC

- Its data folder, `C:\ProgramData\Tweakium`, can only be written by administrators: another account on the PC can't plant a file that Tweakium (which runs as administrator) would read or run.
- Updates come only from this repository's releases. Tweakium checks the size, the SHA-256 published by GitHub and the product name before replacing itself, and once the exe is signed, that the new version is signed by the same publisher.
- Tools it downloads (PresentMon, Autologon, O&O ShutUp10++, UEFI:NTFS) are checked by digital signature or fixed SHA-256 before use. The only scripts it runs from the internet are the two Chris Titus tools (his PowerShell profile and the original WinUtil), from their official addresses and only when you start them. It never starts a hidden `powershell.exe`: its own scripts run inside the app.
- Right-click entries it adds never put a file name inside a command line, so a file name can't inject code.
- Scheduled tasks that start Tweakium as administrator (start with Windows, monitoring, Nvidia colours) are only created when you turn them on, and are never moved to another copy of Tweakium without you.
