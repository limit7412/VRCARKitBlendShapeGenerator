# Troubleshooting

[日本語](troubleshooting.md) | English

## When components become Missing Script after an update

In a project that installed version 0.3.0 or earlier through VCC/ALCOM, updating the package can turn the components already placed into Missing Script.
The packages up to 0.3.0 did not contain `.meta` files, so the GUID that points to the component's script changed on every install.

Even in this state, the settings remain in the prefabs and scenes.
On the first load after the update, the prefabs and scenes under `Assets/` are examined, and if such components are found a dialog asks whether to repair them.
Choosing "Repair" only re-points the reference to the script. The settings do not change.
The rewritten files and the original GUIDs are written to the Console.

If you did not repair from the dialog, or a prefab imported later contains such a component, run Tools > Kx VRC ARKit BlendShape Generator > Repair Missing Components from the menu.

In a project whose asset serialization mode (Project Settings > Editor > Asset Serialization) is not Force Text, files saved in binary form cannot be examined.
VRChat projects use Force Text by default.
