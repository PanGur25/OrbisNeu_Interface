# OrbisNeu_Interface

Windows of **OrbisNeu**, a world editor for Gothic 1, Gothic Sequel and Gothic 2: Night of the Raven.
C#, .NET Framework 4. Builds `OrbisNeu_Interface.dll`, one for all three games.

The editor itself and the installation: [OrbisNeu_Union](https://github.com/PanGur25/OrbisNeu). The list of changes is there too.

> **This interface is temporary.** OrbisNeu will move to a new interface of its own. Until then this one is kept working
> together with the editor, without large changes.

## Build

Needed: Visual Studio 2022 or its Build Tools with MSBuild, the .NET desktop tools and the C++ (x86) tools.

Once, to restore the package DllExport 1.7.4:

```bat
DllExport.bat -action Restore
```

Build:

```bat
build.cmd
```

Result: `OrbisNeu_Interface\bin\x86\Release\OrbisNeu_Interface.dll`.

`build.cmd` of OrbisNeu_Union takes the DLL from there if both repositories are in the same folder and this one is named
`OrbisNeu_Interface`. Use both repositories from the same date: they call each other's functions.

The version of the whole editor is `SPACER_VERSION` in `OrbisNeu_Interface\App\Utils.cs`.

## Contents

Folders inside `OrbisNeu_Interface`:

| Path | Contents |
| --- | --- |
| `App` | main window, start, loading, info window, macros |
| `Interop\Imports.cs` | functions taken from `OrbisNeu_Union.dll` |
| `Interop\Exports.cs` | functions called by `OrbisNeu_Union.dll` |
| `Localization` | captions: Ukrainian, English, German, Polish, Czech |
| `Settings`, `Theme` | settings, keys and colours |
| `Vobs` | objects: `Tree`, `Objects`, `Properties`, `Catalog`, `Selection` |
| `World`, `Materials`, `Particles`, `Report` | what the names say |

Next to it:

| Path | Contents |
| --- | --- |
| `docs` | guide to the group selection: [English](docs/GROUP_SELECTION.md), [Polish](docs/GROUP_SELECTION.pl.md) |
| `tests` | tests of the group selection |

A large window is split into several files of one class, for example `ObjTree.cs`, `ObjTree.Nodes.cs`, `ObjTree.QuickList.cs`.

## Tests

Run from an x86 Visual Studio Developer Command Prompt after the build:

```bat
tests\run-interface-selection-tests.cmd
```

The .NET Framework 4.0 reference assemblies are needed. If they are not in the standard folder, set `NET40_REFERENCE_PATH`.

## Origins

Based on [SpacerNET_Interface](https://github.com/postm1/SpacerNET_Interface) by Liker.
The group selection comes from the [fork](https://github.com/Bezimienny111/SpacerNET_Interface) by Bezimienny111.

## License

[MIT](LICENSE.md)
