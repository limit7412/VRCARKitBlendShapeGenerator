# Running tests in CI

[日本語](ci.md) | English

`.github/workflows/test.yml` runs the EditMode tests for each PR.
The result appears on the PR as the "EditMode Test Results" check.

The tests only read `Editor/`, `Runtime/`, `Tests/`, `package.json` and the workflow itself, so the test job is skipped for PRs that touch none of them.
The `changes` job of the workflow makes that decision, and the test job completes as skipped.
The `paths` filter of `on` is not used, because stopping the workflow there creates no check at all, and the PR could not be merged once the tests are a required status check.
The list of paths used for the decision is written only in the `changes` job. When the tests start reading more files, add them to this list as well.

The `packaging` job of the same workflow verifies how the distribution packages ([packaging.en.md](packaging.en.md)) are built.
It does not use Unity, so it always runs regardless of the license and of the changed paths.
It verifies that every bundled file has a `.meta`, that no GUID is duplicated, that the GUID already distributed (`ARKitBlendShapeGeneratorComponent`) has not changed, that the import destination does not leave `Assets/AtelierKairox/VRCARKitBlendShapeGenerator/`, that no `package.json` for VPM sits at the top level of the booth zip, and that building twice from the same input gives identical bytes.

This repository is not a Unity project, so the workflow assembles a minimal Unity project on each run and places this repository under its `Packages/`.
The VPM dependencies (VRChat SDK / NDMF) cannot be resolved by the Unity Package Manager, so they are installed first with [vrc-get](https://github.com/vrc-get/vrc-get), and then the [game-ci](https://game.ci/) test runner is run.
The game-ci CLI calls git in the project to decide a version even for tests, so the assembled project is turned into a git repository with one empty commit before it is handed over (the details are in the comments in the workflow).
The CLI version is pinned with `UNITY_TEST_RUNNER_CLI_VERSION` in the workflow. The default `latest` resolves the version through the GitHub API, which can fail on shared runners when the unauthenticated rate limit is reached.

## Setting up the Unity license

Running the tests requires registering a Unity account in the repository secrets.
The secrets used depend on the type of license. See the [game-ci documentation](https://game.ci/docs/github/activation) for how to obtain them.

| secret | Content |
| ---- | ---- |
| `UNITY_EMAIL` | Email address of the Unity account (needed for both types) |
| `UNITY_PASSWORD` | Password of the Unity account (needed for both types) |
| `UNITY_SERIAL` | For Pro/Plus. The serial |

With Personal, authentication uses only the email address and the password.
When `UNITY_SERIAL` is registered, it is used instead.

`UNITY_LICENSE`, which registers a license file (`.ulf`), is not used.
A Personal `.ulf` is bound to the identifier of the machine that requested the activation file, and when that identifier changes on the GitHub runner side it is rejected with `Machine bindings don't match` (this actually happened in September 2026. See [issue #96](https://github.com/limit7412/VRCARKitBlendShapeGenerator/issues/96) for details).
It cannot be recreated either, because Unity has discontinued manual activation for Personal and no new `.ulf` can be issued.
If the secret is still registered it is not read, so it can be deleted.

Account authentication for Personal requires that the license client bundled with Unity supports `--include-personal`.
The client (1.12.1) of 2022.3.6f1, the minimum version in `package.json`, does not support it, so CI runs on 2022.3.62f3.
game-ci has confirmed authentication with only the email address and the password on this version.
When UNITY_EMAIL and UNITY_PASSWORD are not set, the test job is skipped and the workflow does not fail.
PRs from forks cannot receive secrets, so they are skipped likewise.

Note that running the tests means running the PR's code in Unity, and that Unity holds the account credentials.
A PR opened from a branch of the same repository can read the secrets, so **write access to this repository is equivalent to access to the credentials**.
If you accept external contributors, consider moving the secrets to a GitHub Environment that requires approval.
