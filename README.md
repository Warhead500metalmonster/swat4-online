<p align="center">
  <img src="docs/banner.png" width="100%" alt="SWAT 4 Online: co-op with your Steam friends">
</p>

<p align="center"><b>English</b> &nbsp;·&nbsp; <a href="README.tr.md">Türkçe</a></p>

**Play SWAT 4 online with your Steam friends, on a modern PC.** No VPN, no port forwarding, no IP addresses. One small program sets up the game, opens a room and connects everyone.

<p align="center"><a href="../../releases/latest"><b>⬇ Download the latest version</b></a></p>

> [!IMPORTANT]
> **The game is not included.** Everyone needs their own copy of SWAT 4 Gold Edition. It is made for and tested with the GOG version.

<p align="center"><img src="docs/program.en.png" width="760" alt="The SWAT 4 Online window"></p>
<p align="center"><img src="docs/room.en.png" width="760" alt="A room with ten players and their connection"></p>

## Install

1. Install SWAT 4 and sign in to Steam.
2. Download **SWAT4-Online.zip** from the [latest release](../../releases/latest) and extract it.
3. Run **SWAT4-Online.exe**. If Windows says it "protected your PC", choose **More info → Run anyway**: the program isn't signed with a paid certificate.

It finds the game by itself, and asks for the folder if it can't.

The program is in **English and Turkish**. English is the default, and the button at the top right switches it.

## Play

| | |
|---|---|
| **Host** | Press **CREATE ROOM**, pick a map and press **OPEN ROOM**. The game opens straight into the co-op lobby. When everyone is in, press **START GAME**. |
| **Join** | Pick your friend's room from the list and press **JOIN**. The game opens and connects when the host is ready. |
| **Alone** | Press **PLAY SOLO**. |

For VIP Escort and the other modes, choose **Other modes** at the bottom of the map list and set up the server in the game.

Always start the game from this program, and keep it open while you play: the connection goes through it. Everyone in the room needs the mod.

## What it does

- **Steam rooms.** Game traffic travels over Steam's peer-to-peer network. Only people in your room can connect. The list shows who is connected and their ping, and a short internet drop doesn't throw anyone out of the game. Steam shows "Spacewar" while you play, because the program uses Valve's test app ID.
- **Up to 10 players in co-op**, 16 in the other modes. The Stetchkov Syndicate expansion supports this by itself, so rooms use it by default.
- **Widescreen done properly.** Your screen's resolution, with a wider field of view instead of a cropped picture. The usual `.ini` FOV setting does nothing in SWAT 4; this changes the value the game really uses.
- **Readable text at 1440p and 4K.** Fonts are made larger with the game's own tools.
- **Borderless window** that stays on the main monitor and doesn't minimize when you switch away. Can be turned off.
- **Smoother edges.** Jagged edges are softened (FXAA). Can be turned off.
- **Walk and turn while leaning.** Holding Q or E no longer stops you, limits how far you can turn, or makes you too wide for a doorway.
- **Crouch with Ctrl**, as in newer games. C still works, and Ctrl is left alone if you gave it another job.
- **Players don't block each other.** Walls, suspects and civilians still do.
- **Direct mouse input**, without the game's smoothing and slowing of small movements.
- **Updates itself** from this page's releases when it starts, checked against a SHA-256 checksum, and never during a game.
- **Removes cleanly.** Originals are backed up first, and **REMOVE MOD** under Settings puts them back.

## Good to know

- Public servers reject modified files. Remove the mod before joining one.
- This is new. Please report problems [here](../../issues), with a screenshot.

## Building

You need Windows, [LLVM](https://llvm.org) (for the 32-bit graphics bridge) and `steam_api64.dll` from the Steamworks SDK (one that exports `SteamAPI_SteamNetworkingSockets_SteamAPI_v013`), placed in `src`.

```powershell
sh src/derle-d3d9.sh     # d3d9.dll, the borderless bridge (from Git Bash)
.\src\derle.ps1          # SWAT4-Online.exe, with the C# compiler that ships with Windows
```

| File | |
|---|---|
| `src/Api.cs`, `src/Steam.cs` | Steam lobby and the UDP tunnel |
| `src/Yama.cs` | Finds, backs up, patches and restores the game |
| `src/Guncelle.cs` | Updates |
| `src/Pencere.cs`, `src/Tasarim.cs` | The window and its look |
| `src/Dil.cs` | English and Turkish |
| `src/d3d9.c`, `src/fxaa.hlsl` | Borderless window, edge smoothing, frame limiter, leaning and player collision |

---

## Legal

- **License.** The code in this repository is under the [MIT License](LICENSE). It comes without any warranty.
- **Not included in that license.** SWAT 4 itself, which isn't here at all, and Valve's `steam_api64.dll`, which is inside the released program and stays under Valve's own terms. The window's background picture (`src/arka.jpg`) isn't included either and belongs to its owner.
- **Trademarks.** Unofficial fan project. Not affiliated with or endorsed by Irrational Games, Sierra, Activision, GOG or Valve. SWAT 4 and its trademarks belong to their owners.
- **Privacy.** No analytics, ads or tracking.
  - **Steam** carries the rooms and the game traffic. Friends see your Steam name and room, and Valve's own privacy policy applies. Depending on your Steam settings the connection can be direct, and then the other players' computers can see your IP address.
  - **GitHub** is asked for the latest version at every start, and sees your IP address like any website.
  - **On your PC**, settings and backups of the changed files stay in `%LOCALAPPDATA%\SWAT4Online` and the game's folder. If the game freezes for half a minute, `donma.dmp` is written to `%LOCALAPPDATA%\SWAT4Online` to help find the cause. `baglanti.log`, in the same folder, keeps a short connection history with your friends' Steam names. Neither is ever sent anywhere.
