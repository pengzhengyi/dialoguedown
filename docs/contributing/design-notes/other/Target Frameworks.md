# Target Frameworks

> [!NOTE]
> Status: **implemented**. All projects in the solution target `net10.0`,
> including the libraries a game references, the CLI, and the tests.

## Compatibility

.NET 10 is the supported LTS target. Microsoft ended servicing for .NET 8 and
.NET 9 on November 10, 2026; see the [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).

A game must target .NET 10 or later to reference the libraries. The planned Godot
integration uses the Godot 4.8 .NET line, which
[requires .NET 10 or later](https://godotengine.org/article/dev-snapshot-godot-4-8-beta-5/).
The 4.8 line is still in prerelease at the time of this change. A default Godot
4.7 C# project targets an older framework and cannot reference these builds as
configured. Installing a newer SDK alone does not retarget a game.

Treat export compatibility as a separate check: load and play a DialogueDown
playbook in a Godot .NET export on each intended platform before shipping a
game. If older consumers still need support, restore dual-targeting and its
test coverage before publishing a release that depends on the new floor.

## Build and verification

The SDK version in `global.json` controls which SDK contributors can build with;
the target in each project controls the API surface and the minimum framework
for consumers. CI installs .NET 10 and runs each test project once. The
frontend infrastructure tests check that the libraries retain the `net10.0`
target.

`DialogueDown.Cli` is the published .NET tool. It uses .NET 10 independently of
Godot. The target framework does not change the playbook's JSON contract.
