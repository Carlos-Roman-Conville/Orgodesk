# Publishing Orgodesk

Orgodesk is **free, every feature, with no trial and no key** from 1.2.0 (Rex, 2026-12-07, suite
`release/ROLLOUT-PLAN.md`, decision 4). The only paid part is the **AI connection** (command mode `--orgo-command` and
Bit through OrgoAI), sold as the suite bundle; its gate is the kit's (`Sales.Commands`, `CommandLicense`), not Orgodesk's.

The paid setup this page used to describe (14-day trial, Gumroad keys, 5 PCs per key, weekly rechecks, the licence
window) was removed in 1.2.0; it is in git history (this file at a2f13ec). Copies sold before 1.2.0 keep their
`%APPDATA%\orgodesk\license.json` and `HKCU\Software\Orgodesk` values; 1.2.0 never reads or deletes them.

## Your steps (things only you can do)

1. **The Orgodesk page on Gumroad** (`Sales.StoreUrl`): change it to a free download, without licence keys, and
   upload the 1.2.0 installer. What to tell people who bought 1.0.1 is your call. [[Rex]]
2. **The suite bundle's product id** goes into crc-appshell (`OrgoSuite.BundleProductId`). Until it is set, a Release
   build stops at CS0020 in `Sales.cs`, so the AI connection never ships free.
3. **Build the release.** `build-installer.bat` (installer) or `release.bat` (single exe plus readme, EULA, notices,
   changelog). `release.bat` runs the Core tests first; run `dotnet test Orgodesk.sln` before either.
4. **`UpdateUrl`** in `src/Orgodesk.App/Sales.cs`: the https address of the version file (see "Update notice"
   below). Empty = no update notice.

## Store page copy

**Title:** Orgodesk: organize your Windows desktop into boxes

**Short line:** Group your desktop icons into labelled boxes that roll up, hide and switch with one click.

**Description:**

> Your desktop, sorted. Orgodesk turns your Windows 11 desktop into tidy, labelled boxes called Orgos.
>
> - **Orgos:** drag a box on the desktop, drop icons in, give it a title. Resize, move and snap them into place.
> - **Roll up:** double-click a title to fold an Orgo down to its title bar. Turn on auto-roll and it opens when you hover over it.
> - **Quick hide:** double-click empty desktop to hide every icon, and double-click again to bring them back.
> - **Folder portals:** an Orgo can show a live view of any folder (Downloads, a project folder) right on the desktop.
> - **Desktop pages:** several desktops' worth of Orgos; swipe or click to switch.
> - **Auto-sort rules:** new files land in the right Orgo by type or name.
> - **Presets and snapshots:** save a layout and switch back to it any time.
> - **Safe:** Orgodesk never moves or changes your files. Exit it and your normal desktop is back exactly as it was.
>
> **Free**, everything included. With the OrgoAI suite bundle, an AI assistant can arrange your Orgos for you.
>
> Requires Windows 11 (64-bit). Windows 10 is not supported. Close any other desktop organizer before running it.

**Windows warning note (put it on the page and in the readme):**

> Windows may show "Windows protected your PC" the first time, because Orgodesk is from a new, independent developer.
> Click **More info**, then **Run anyway**. You only need to do this once.
>
> If your PC has **Smart App Control** turned on, Windows blocks apps that aren't code-signed yet and gives no
> "Run anyway" button. Orgodesk isn't signed yet.

**Signing** waits on Rex's decision 3 in the suite's `release/ROLLOUT-PLAN.md`.

## README-buyers.txt (ships with the exe)

A real file: [README-buyers.txt](README-buyers.txt). `release.bat` copies it, `legal/EULA.md` (as EULA.txt),
THIRD-PARTY-NOTICES.txt and CHANGELOG.md next to the exe.

## Launch posts

Read each subreddit's self-promotion rules first. Several allow it only on certain days or in a weekly thread.
Post a GIF, not just a link.

**r/Windows11 / r/software / r/desktops**

> **I made a free desktop organizer for Windows 11**
>
> I got tired of a desktop full of icons, so I built Orgodesk: drag boxes ("Orgos") on the desktop, drop icons in,
> roll them up, quick-hide everything with a double-click, and keep folder portals and multiple desktop pages.
> [GIF]
> It doesn't move your files; exiting gives you your normal desktop back.
> Feedback and bug reports very welcome. Link: <StoreUrl>

**AlternativeTo:** add Orgodesk as an alternative to Stardock Fences, with the short line and the screenshots.
Tags: desktop organizer, desktop icons, Windows.

**Product Hunt:** tagline "Tidy Windows desktop icons into boxes that roll up and hide", with the GIF as the first image.

Say "an alternative to Fences" only in comparisons. Never use Stardock's logo or screenshots, and don't imply any link
to them. One line in the description is enough: "Orgodesk is independent and not affiliated with Stardock."

## Screenshots and GIF to capture (in the VM)

1. A messy desktop next to the same desktop organized into 4 Orgos.
2. An Orgo rolling up and peeking open (GIF, about 5 seconds).
3. Quick hide: double-click, icons gone, double-click, icons back (GIF).
4. A folder portal showing Downloads.
5. The tray menu and the Settings window.

Use a clean wallpaper and fake file names, never your real desktop.

## Update notice

Orgodesk can say a new version is out. It reads one small file you host, at start and once a day:

```json
{"version": "1.2.1", "url": "https://<you>.gumroad.com/l/orgodesk", "notes": "Fixes a slow memory leak."}
```

- `version`: the newest released version. Anyone running an older one gets a tray balloon (once per release) and a
  line at the top of the tray menu. Same or older: nothing happens.
- `url`: the page to open when they click. It must start with `https://`, on the host of `StoreUrl` or of the
  version file.
- `notes`: optional, one short sentence (cut at 200 characters).

**Where to host it:** any plain https address you control that will not move, because every copy keeps asking that
address. A file on `crc-solutions.org` is the natural choice. Do not use a GitHub raw link while the repo may go private.

**To announce a release:** upload the new installer first, then change `version` in the file. Check it by choosing
"Check for a new version now" in the tray menu of an older build.

**What it never does:** download, install or run anything, or send anything about the person. They can untick
"Tell me when a new version is out" in Settings. An unreachable or broken file just means no notice.
