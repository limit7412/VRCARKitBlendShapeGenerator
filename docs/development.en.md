# Development environment and running tests

[日本語](development.md) | English

The tests of the generation logic are EditMode tests in `Tests/Editor`.
Meshes are read and written through `IMeshRepository`, so the tests swap in an in-memory implementation (`FakeMeshRepository`) and verify the logic without `UnityEngine.Mesh`.

When you change `Editor/` or `Runtime/`, run the tests locally before opening a PR.
CI runs them too ([ci.en.md](ci.en.md)), but they are skipped in repositories and forks where the Unity license secrets are not set.

1. Place this repository under `Packages/` of a Unity project (a copy installed through VCC/ALCOM cannot be edited, so put a clone there directly during development)
2. Add the package name to `testables` in `Packages/manifest.json`

    ```json
    {
      "dependencies": { },
      "testables": [ "com.qazx7412.kx-vrc-arkit-blendshape-generator" ]
    }
    ```

3. Open Window > General > Test Runner from the Unity menu
4. Run `ARKitBlendShapeGenerator.Editor.Tests` in the EditMode tab

Without the `testables` entry, the test assembly is not compiled and does not appear in the Test Runner list.
The tests are not part of the distributed packages (their contents are described in [packaging.en.md](packaging.en.md)).
