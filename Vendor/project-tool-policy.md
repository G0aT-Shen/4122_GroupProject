# Project tool dependency policy

The twelve formerly machine-local UPM packages are stored here at their existing
versions. Their upstream licenses and `tool-package-provenance.json` source hashes
are retained. No package version was upgraded for this relocation.

Project changes to the Unity MCP packages:

- Runtime, test-file and addon assemblies use the Editor platform in this game.
- The NuGet importer excludes every tool DLL from player builds.
- Roslyn is supplied by the pinned CSharp Console 4.12 assemblies; the duplicate
  MCP NuGet copies are disabled. This does not delete the source package cache.
- Turning off Any Platform also clears its old Editor exclusion. Both flags must
  settle together so dependency restoration does not cause repeated reimports.

CSharp Console already gates its runtime assembly to development builds or the
Editor. Its bundled compiler assemblies are under Editor and are not shipped.
PlayerPrefsEx remains the unchanged upstream support package.

The fixed 45 NuGet DLLs are included under `Assets/Plugins/NuGet`, with their
Editor-only importer metadata. This is required before the first compilation:
the upstream ready defines persist in ProjectSettings and otherwise enable tool
code before a missing-DLL resolver can start. Each DLL was verified byte-for-byte
against its pinned package from nuget.org. Package hashes and DLL provenance are
in `nuget-tool-dependencies.json`; original licenses and package specifications
are in `nuget-tool-licenses/`.

Run `python tools/check_portable_dependencies.py` from the project root. A clean
checkout still needs internet access for fixed Unity registry dependencies;
it no longer requires the original developer's absolute disk paths or a NuGet
download before the first compilation.
