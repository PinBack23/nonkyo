# NOnkyo
**Windows 10/11 (64 bit), no installation needed: unzip the package and start `NOnkyo.WpfGui.exe`**
This is a library and a GUI to communicate with Onkyo AV receivers over the network.

The library uses eISCP (Integra Serial Control Protocol over Ethernet) to control the receivers over an ethernet network connection.

## Features
* Auto Detect receiver
* Control volume and mute
* Tuner selection
* OSD Control
* Chose input selector and listening mode
* Net resources
* Show title, album and artwork
* Zone support
* Audiocontrol like bass or treble
* 3 presets to save and restore audio settings (volume, treble, bass, center lvl and subwoofer lvl)
* Provide a minimal REST-Api with a web-interface 
## Not implemented yet
* Speaker level
* Commands via RIHD
* Universal port commands
* CD / DVD Player commands
## Detail
The application targets .NET 10. To build it you need the .NET 10 SDK.

Create the portable package (contains .NET) in `bin\Portable`:
```
dotnet publish src\NOnkyo.WpfGui -p:PublishProfile=Portable
```
To update, unzip the new version. The audio presets are kept, the connection and server settings have to be entered again after a version or folder change.

Logging is performed via [NLog](https://nlog-project.org/). By Default there is no logging configuration file defined.
To enable logging copy a NLog.config file to the Exe Folder.
[Microsoft.Extensions.DependencyInjection](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection) is used as IoC container. There is a command line argument "FAKE" which init the IoC container with Fake classes.
The GUI is a WPF-Application (my very first) and is designed with [MahApps.Metro](https://mahapps.com).
## Remarks
The project is only tested with **Onkyo TX-NR509** receiver.
Users have reported that the program also works with following receivers:
* TX-NR709
* TX-NR414
* TX-8050
* TX-NR818
* TX-NR515
* TX-NR525
* TX-NR929
## Screenshot
![](docs/Home_NetRemote.png)
![](docs/Home_Settings.png)
![](docs/Home_SelectTracks.png)
