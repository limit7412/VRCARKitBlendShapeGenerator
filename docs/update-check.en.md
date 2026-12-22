# Update check and reinstalling

[日本語](update-check.md) | English

The update check asks [Releases](https://github.com/limit7412/VRCARKitBlendShapeGenerator/releases/latest) whether a newer version has been published.
The query runs automatically when the editor loads, so you do not need to open the inspector.

The editor makes an outbound request, but the only thing it sends is the request for the release information, at most once a day.
If you do not want this request, turn it off in Preferences > ARKit BlendShape Generator.
When it is off, no query is made and no update notice is shown.

You are notified only when a stable version is published.
If you have a pre-release installed (`0.1.10-test4` and so on), the stable release of the same version is also treated as an update once it is out.

## How the handling differs by installation method

How an update is applied depends on how the package was installed, so the handling differs accordingly.

Under `Packages/` (installed through VCC/ALCOM), the inspector only tells you that a new version is available.
VCC/ALCOM manages the version in `vpm-manifest.json`, and replacing the files from here would make its record disagree with what is actually installed.

Under `Assets/` (installed from the unitypackage), the package can update itself.
When it finds a new version, it tells you in a dialog, once per version.
If you choose "Later" there, you can run the update at any time from the "Update" button at the top of the inspector.

## How the update works

The update downloads the booth zip from Releases, verifies it against the digest (sha256) that GitHub reports, and then imports it.
Before importing, it deletes the files that no longer exist in the new version and saves a copy of the current folder under `Temp/`.
The import cannot be undone, so you are asked to confirm before it runs.
If you have edited files in the folder yourself, back them up first.

This update is not available when the folder has been moved away from `Assets/AtelierKairox/VRCARKitBlendShapeGenerator/`.
The import destination is decided by the unitypackage and does not follow the folder's current location, so running the update would leave two copies of the same assemblies in the project.
In that case, update by following "Reinstalling by hand" below.

## Reinstalling by hand

To reinstall by hand, delete the whole `Assets/AtelierKairox/VRCARKitBlendShapeGenerator/` folder and then import the new unitypackage.
Importing a unitypackage only adds and overwrites files, so overwriting alone leaves behind the files that the new version removed.

Components already added to your avatars are not lost when you delete the folder and reinstall.
The GUIDs of the distributed files are fixed in the repository so that references stay intact across versions.
