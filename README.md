DepotDownloader
===============

> **Note (fork, work in progress):** This is a fork of [SteamRE/DepotDownloader](https://github.com/SteamRE/DepotDownloader).
> It is still under active development; all modifications live on the `modified` branch.
> This fork adds a local depot key cache so depots can be re-downloaded **without logging into a Steam account**,
> which is useful on shared/public machines where entering account credentials is risky.
> See [Depot key cache](#depot-key-cache-login-free-downloads) below.

Steam depot downloader utilizing the SteamKit2 library. Supports .NET 8.0

This program must be run from a console, it has no GUI.

## Installation

### Download, build, and run

``` git clone https://github.com/eeswes/DepotDownloader
cd DepotDownloader
dotnet run --project DepotDownloader --and-your-parameters like this
```

## Usage

### Downloading one or all depots for an app
```powershell
./DepotDownloader -app <id> [-depot <id> [-manifest <id>]]
                 [-username <username> [-password <password>]] [other options]
```

For example: `./DepotDownloader -app 730 -depot 731 -manifest 7617088375292372759`

By default it will use anonymous account ([view which apps are available on it here](https://steamdb.info/sub/17906/)).

To use your account, specify the `-username <username>` parameter. Password will be asked interactively if you do
not use specify the `-password` parameter.

### Downloading a workshop item using pubfile id
```powershell
./DepotDownloader -app <id> -pubfile <id> [-username <username> [-password <password>]]
```

For example: `./DepotDownloader -app 730 -pubfile 1885082371`

### Downloading a workshop item using ugc id
```powershell
./DepotDownloader -app <id> -ugc <id> [-username <username> [-password <password>]]
```

For example: `./DepotDownloader -app 730 -ugc 770604181014286929`

### Depot key cache (login-free downloads)

Depot keys obtained while logged in are cached in `depotkeys.json` inside a per-user cache directory:
- Linux: `$HOME/.cache/DepotKeyCache`
- Windows: `%USERPROFILE%\.cache\DepotKeyCache`

On later runs the cached keys are reused automatically, so you can re-download the same depots without
logging in again (an anonymous Steam connection is still used to reach the CDN):

```powershell
# first run: login once, keys are cached after they are fetched
./DepotDownloader -app 70 -depot 1 -username <user> -remember-password

# later runs: no account needed
./DepotDownloader -app 70 -depot 1
```

Keys can also be imported from SteamTools-style lua files (as produced by tools such as Luie),
which contain lines like `addappid(<depotid>, 1, "<key>")` and `setManifestid(<depotid>, "<manifestid>")`:

```powershell
./DepotDownloader -import-lua 70.lua
./DepotDownloader -app 70 -depot 1
```

Notes:
- Login-free downloads require explicit `-depot` ids whose keys are present in the cache.
- The manifest id is taken from `-manifest`, from the cache (lua import or a previous download),
  or from Steam when available; otherwise specify `-manifest <id>` explicitly.
- If a cached key turns out to be invalid (manifest filenames or chunk data fail to decrypt),
  it is removed from `depotkeys.json` automatically. Login again or import an updated lua file
  to obtain a fresh key.
- `depotkeys.json` contains secret depot keys: keep it private, do not commit it.
- `-clean-cache` deletes the whole cache directory on this machine. It can be combined with
  `-import-lua` (clean then re-import) or with a download (clean then run).

## Parameters

#### Authentication

Parameter               | Description
----------------------- | -----------
`-username <user>`      | the username of the account to login to for restricted content.
`-password <pass>`      | the password of the account to login to for restricted content.
`-remember-password`    | if set, remember the password for subsequent logins of this user. (Use `-username <username> -remember-password` as login credentials)
`-qr`                   | display a login QR code to be scanned with the Steam mobile app
`-no-mobile`            | prefer entering a 2FA code instead of prompting to accept in the Steam mobile app.
`-loginid <#>`          | a unique 32-bit integer Steam LogonID in decimal, required if running multiple instances of DepotDownloader concurrently.

#### Downloading

Parameter                | Description
------------------------ | -----------
`-app <#>`               | the AppID to download.
`-depot <#>`             | the DepotID to download.
`-manifest <id>`         | manifest id of content to download (requires `-depot`, default: current for branch).
`-ugc <#>`               | the UGC ID to download.
`-pubfile <#>`           | the PublishedFileId to download. (Will automatically resolve to UGC id)
`-branch <branchname>`   | download from specified branch if available (default: Public).
`-branchpassword <pass>` | branch password if applicable.

#### Download configuration

Parameter               | Description
----------------------- | -----------
`-all-platforms`        | downloads all platform-specific depots when `-app` is used.
`-os <os>`              | the operating system for which to download the game (windows, macos or linux, default: OS the program is currently running on)
`-osarch <arch>`        | the architecture for which to download the game (32 or 64, default: the host's architecture)
`-all-archs`            | download all architecture-specific depots when `-app` is used.
`-all-languages`        | download all language-specific depots when `-app` is used.
`-language <lang>`      | the language for which to download the game (default: english)
`-lowviolence`          | download low violence depots when `-app` is used.
`-dir <installdir>`     | the directory in which to place downloaded files.
`-filelist <file.txt>`  | the name of a local file that contains a list of files to download (from the manifest). prefix file path with `regex:` if you want to match with regex. each file path should be on their own line.
`-validate`             | include checksum verification of files already downloaded.
`-manifest-only`        | downloads a human readable manifest for any depots that would be downloaded.
`-cellid <#>`           | the overridden CellID of the content server to download from.
`-max-downloads <#>`    | maximum number of chunks to download concurrently. (default: 8).
`-use-lancache`         | forces downloads over the local network via a Lancache instance.
`-import-lua <file.lua>` | import depot keys and manifest ids from a SteamTools-style lua file into the local key cache. exits after import unless `-app` is also given.
`-clean-cache`          | delete the local depot key cache directory. exits afterwards unless `-app` or `-import-lua` is also given.
`-insecure`             | skip TLS certificate validation. useful with local HTTPS proxies such as Steamcommunity302 whose CA is not trusted by the system.

#### Other

Parameter               | Description
----------------------- | -----------
`-debug`                | enable verbose debug logging.
`-V` or `--version`     | print version and runtime.

## Frequently Asked Questions

### Why am I prompted to enter a 2-factor code every time I run the app?
Your 2-factor code authenticates a Steam session. You need to "remember" your session with `-remember-password` which persists the login key for your Steam session.

### Can I run DepotDownloader while an account is already connected to Steam?
Any connection to Steam will be closed if they share a LoginID. You can specify a different LoginID with `-loginid`.

### Why doesn't my password containing special characters work? Do I have to specify the password on the command line?
If you pass the `-password` parameter with a password that contains special characters, you will need to escape the command appropriately for the shell you are using. You do not have to include the `-password` parameter on the command line as long as you include a `-username`. You will be prompted to enter your password interactively.

### I am getting error 401 or no manifest code returned for old manifest ids
Try logging in with a Steam account, this may happen when using anonymous account.

Steam allows developers to block downloading old manifests, in which case no manifest code is returned even when parameters appear correct.

### Why am I getting slow download speeds and frequent connection timeouts?
When downloading old builds, cache server may not have the chunks readily available which makes downloading slower.
Try increasing `-max-downloads` to saturate the network more.

### I am getting SSL/certificate errors (e.g. "The remote certificate is invalid") while using Steamcommunity302
Steamcommunity302 redirects Steam domains to a local proxy whose CA certificate may not be trusted by .NET
(on Linux, .NET uses the system OpenSSL trust store). Either install the proxy's CA certificate into your
system trust store, or run DepotDownloader with `-insecure` to skip certificate validation.

### A cached depot key stopped working
Steam depot keys can be rotated by Valve. When DepotDownloader detects that a cached key fails to decrypt
manifest filenames or chunk data, it removes the key from `depotkeys.json` automatically.
Login with `-username` again or import an updated lua file to refresh the key.
