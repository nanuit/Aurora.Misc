# Aurora.Misc

Small helpers for applications: starting programs, build date, updates, encodings, texts from bytes and the Windows theme.

```
dotnet add package Aurora.Misc
```

Targets: .NET Framework 4.8 and .NET 6 to 10. License: GPL-3.0-or-later.

## Contents

- [Overview](#overview)
- [Starting programs](#starting-programs)
- [Version and build date](#version-and-build-date)
- [Updates](#updates)
- [Texts and bytes](#texts-and-bytes)
- [Encodings](#encodings)
- [Windows theme](#windows-theme)
- [Known limitations](#known-limitations)

## Overview

| Namespace | Class | Purpose |
|---|---|---|
| `Aurora.Misc.Process` | `Launch`, `LaunchStatus` | opens files and starts programs |
| `Aurora.Misc.Application` | `ApplicationInfo`, `BuildDateAttribute` | version and build date of an assembly |
| `Aurora.Misc.Updater` | `Updater`, `Update` | looks for a new version on a web server, downloads and installs it |
| | `UpdateErrorException`, `UpdateNotFoundException` | results of reading the control file |
| `Aurora.Misc.String` | `StringExtensions` | readable texts from bytes, bytes from hexadecimal texts |
| `Aurora.Misc.Converter` | `UintExtensions` | BCD numbers |
| `Aurora.Misc.Encoding` | `EncodingHandler` | lists encodings and finds them by name |
| `Aurora.Misc` | `Theme` | light or dark theme of Windows (Windows only) |

## Starting programs

`Launch.Open` opens a file, directory or address with the application assigned to it and does not wait:

```csharp
Launch.Open(@"C:\docs\manual.pdf");
Launch.Open("https://github.com/nanuit/Aurora");
Launch.Open("build.cmd", @"C:\projects\demo");
```

It throws an exception if the file cannot be opened.

`Launch.Execute` starts a program and waits until it ends. Environment variables like `%TEMP%` in the command and the parameters are replaced:

```csharp
LaunchStatus status = Launch.Execute("robocopy.exe", @"C:\source %TEMP%\target", out int exitCode);
if (status == LaunchStatus.ERROR)
    Console.WriteLine($"exit code {exitCode} {Launch.LastError?.Message}");
```

| Result | Meaning |
|---|---|
| `SUCCESS` | the program ended with exit code 0 |
| `ERROR` | the exit code is not 0, or the program could not be started; the exception is in `Launch.LastError` |
| `TIMEOUT` | the program is still running after the timeout |

`LastError` is static and is not reset by a successful call. A further overload has a timeout in milliseconds (0 waits without limit). The program is not ended after the timeout:

```csharp
LaunchStatus state = Launch.Execute("setup.exe", "/silent", 5000, out int code);
if (state == LaunchStatus.TIMEOUT)
    Console.WriteLine("still running");
```

## Version and build date

```csharp
Assembly assembly = Assembly.GetExecutingAssembly();

Version version = assembly.GetVersion();
DateTime built = assembly.GetCustomAssemblyLinkDateLocal();
DateTime builtUtc = assembly.GetCustomAssemblyLinkDateUtc();
```

The build date needs an attribute in the project file of the assembly:

```xml
<ItemGroup>
  <AssemblyAttribute Include="Aurora.Misc.Application.BuildDateAttribute">
    <_Parameter1>$([System.DateTime]::UtcNow.ToString("u"))</_Parameter1>
  </AssemblyAttribute>
</ItemGroup>
```

Without it `GetCustomAssemblyLinkDateUtc` returns `default(DateTime)`. The attribute stores the date in `UtcBuildTimeStamp`.

`assembly.CompiledDate()` and `ApplicationInfo.GetLinkerTimestamp(path)` read the time stamp from the header of the file. This only works for files built with `<Deterministic>false</Deterministic>`: the .NET SDK writes a hash there by default, which gives a meaningless date.

## Updates

The web server provides a text file with four lines:

```
1.2.0.0
https://example.com/download/setup.exe
%TEMP%\setup.exe
/silent
```

| Line | Content |
|---|---|
| 1 | version, required |
| 2 | address of the file to download, required |
| 3 | command to install it, optional |
| 4 | parameters of the command, optional |

```csharp
Updater updater = new Updater("https://example.com/download/version.txt");
updater.NoUpdateFound += () => Console.WriteLine("up to date");
updater.UpdateError += error => Console.WriteLine(error);
updater.UpdateFound += update =>
{
    Console.WriteLine($"version {update.VersionNumber}");
    update.DownloadComplete += loaded => loaded.Install();
    update.DownloadError += (_, error) => Console.WriteLine(error);
    update.InstallationComplete += _ => Console.WriteLine("installation started");
    update.InstallationError += (_, error) => Console.WriteLine(error);
    update.Download();
};
updater.CheckforUpate(new Version(1, 1, 0, 0));
```

`CheckforUpate` (the name is spelled this way), `Download` and `Install` return immediately. The events are raised on a thread of the thread pool: change to the user interface thread before you use controls.

`InstallationComplete` means that the installation was started, not that it has ended. `Download` stores the file in the temporary directory, the path is in `DownloadedFiles`. The properties `DownloadPath`, `Command` and `Parameters` contain the lines of the control file. `SetProxy(server, port, user, password, useSSL)` sets a proxy for reading the control file.

**Security:** The downloaded file is started without checking a signature or checksum, and the control file decides which command is run. Only use `https` addresses of a server you control.

## Texts and bytes

```csharp
byte[] bytes = "0A:FF:10".BytesFromHexString();       // also "0A-FF-10" and "0AFF10"
string readable = new byte[] { 65, 13, 10 }.StringFromByte();   // A\x0D\x0A
string visible = "A\tB".StringFromByte();                       // A\x09B

byte[] bcd = 12345u.ConvertToBcd(4);                  // 12 34 5F FF
```

`StringFromByte` shows values below 32 as `\x` and two digits. `ConvertToBcd` starts at the left and fills the unused digits with `F`.

## Encodings

```csharp
List<string> names = EncodingHandler.GetNamesFromEncodings();
Encoding utf8 = EncodingHandler.GetEncodingFromName("utf-8");
List<Encoding> some = EncodingHandler.GetEncodingsFromNames(new List<string> { "UTF-8", "utf-16" });
string name = EncodingHandler.GetNameFromEncoding(Encoding.UTF8);
```

`EncodingHandler.Encodings` contains the encodings of the system. On .NET these are only Unicode, ASCII and ISO-8859-1. Code pages like Windows-1252 need `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)` before the first access.

`GetEncodingFromName` distinguishes upper and lower case (`UTF-8` returns `null`), `GetEncodingsFromNames` does not.

## Windows theme

```csharp
Theme theme = new Theme();
theme.WindowsThemeChanged += newTheme => Console.WriteLine(newTheme);
Theme.WindowsTheme current = theme.WatchTheme();
```

`WatchTheme` returns the theme of the applications (`Light` or `Dark`), raises `WindowsThemeChanged` once and then with every change. Changes are reported on another thread. `CurrentWindowsTheme` is only valid after this call. The watching cannot be stopped.

## Known limitations

- `ConvertToBcd` throws an `IndexOutOfRangeException` if the number has more digits than fit into the array.
- `BytesFromHexString` throws an exception for an odd number of digits and for other separators such as spaces.
- `StringFromByte` for texts uses only the lower byte of each character: characters above 255 are shown wrongly.
- `Theme` throws an exception on systems other than Windows.
