# Kx VRC ARKit BlendShape Generator

[日本語](README.md) | English

I wanted to use face tracking hardware with avatars that have no BlendShapes for it, so I had Claude Code build something that generates ARKit BlendShapes from an avatar's existing expressions.
It is a simple tool for my own use, and the code is 100% generated, so please do not expect maintenance.

The description below is generated.

An NDMF plugin that automatically generates ARKit BlendShapes from VRChat/MMD BlendShapes.
Used together with Jerry's Templates, it lets you add face tracking support to an avatar that does not have it.

The detailed documents under `docs/` are written in Japanese.

## Requirements

- Unity 2022.3.6f1 or later
- [NDMF](https://ndmf.nadena.dev/) 1.5.0 or later (the preview mechanism was added in NDMF 1.5.0, so the 1.4 series does not compile)
- VRChat SDK (Avatars)

## Installation

### Via VCC/ALCOM (recommended)

1. Add the [VPM repository](https://limit7412.github.io/vcc-vpm/) to VCC/ALCOM
2. Add "Kx VRC ARKit BlendShape Generator" to your project

### Manual installation

1. Download the zip file from Releases
2. In the VCC project management screen, choose "Add Package" → "Add from Archive"
3. Select the downloaded zip file

### booth version (unitypackage)

`VRCARKitBlendShapeGenerator_<version>.zip` in Releases contains a single unitypackage.
Extract it and drag it into Unity, and it is imported into `Assets/AtelierKairox/VRCARKitBlendShapeGenerator/`.

**Do not install it together with the VPM version.**
Both use the same assembly name, so a project that contains both does not compile.

You can update from the notification described in "Update check" below.
The steps for reinstalling by hand are in [docs/update-check.md](docs/update-check.md).

### Update check

When the editor loads, the tool automatically asks [Releases](https://github.com/limit7412/VRCARKitBlendShapeGenerator/releases/latest) whether a new version is available.
The editor communicates with the outside, but it only sends a request for the release information, at most once a day.
If you do not want this communication, you can turn it off in Preferences > ARKit BlendShape Generator. When it is off, nothing is requested and no update notification appears.

You are notified only when a stable version is released.

Under `Packages/` (installed via VCC/ALCOM), the inspector only tells you that a new version is available, and you update with VCC/ALCOM.
Under `Assets/` (installed from the unitypackage), you can update directly from the notification dialog or from the "Update" button shown at the top of the inspector.

How the update works and what to watch out for (the backup taken before importing, the limitation when the folder has been moved, and so on) are in [docs/update-check.md](docs/update-check.md).

## Usage

### Basic usage

1. Right-click the avatar in the hierarchy and choose **Kx VRC ARKit BlendShape Generator** > **Kx ARKit BlendShape Generator**
2. Add [Jerry's Templates (MA version)](https://github.com/Adjerry91/VRCFaceTracking-Templates) to the avatar
3. The ARKit BlendShapes are generated automatically on upload

Step 1 creates an object with the component attached, as a child of the object you right-clicked.
You can move the created object anywhere inside the avatar.
If the avatar already has the component, no new one is created and the existing component is selected.

You can also attach the component directly to an existing object in the avatar.
Select the object and add Inspector > Add Component > **KxVRCARKitBlendShapeGenerator** > **Kx VRC ARKit BlendShape Generator**.
It can be attached to the avatar root, to the object that has the face mesh, or to any other object.
Only one component is used per avatar.
If there are several, a warning is shown, and the build processes only the one on the avatar root (or, if there is none there, the first one found in the hierarchy). They are not removed automatically, so delete the ones you do not need.

A component attached directly to the avatar root can be moved to a dedicated object while keeping its settings.
Right-click the avatar in the hierarchy and choose **Kx VRC ARKit BlendShape Generator** > **Move Generator from Avatar Root to Separate Object**.
Choosing **Move to Separate Object** from the component's gear menu in the Inspector does the same.
A `Kx ARKit BlendShape Generator` object is created as a child of the avatar root, and the component moves there.
The move can be reverted with a single Undo.

The settings, custom mappings and how to use the preview are described in [docs/usage.md](docs/usage.md).

## Supported BlendShapes

The following ARKit BlendShapes are generated automatically:

- **Eyes**: eyeBlinkLeft/Right, eyeSquintLeft/Right, eyeWideLeft/Right
- **Gaze**: eyeLookUpLeft/Right, eyeLookDownLeft/Right, eyeLookInLeft/Right, eyeLookOutLeft/Right
- **Brows**: browDownLeft/Right, browInnerUp, browOuterUpLeft/Right
- **Mouth**: jawOpen, jawLeft/Right/Forward, mouthFunnel, mouthSmileLeft/Right, mouthFrownLeft/Right, mouthLeft/Right, mouthUpperUpLeft/Right, mouthLowerDownLeft/Right, mouthStretchLeft/Right, mouthClose, mouthShrugUpper/Lower, mouthPress
- **Cheeks**: cheekPuff, cheekSquintLeft/Right
- **Nose**: noseSneerLeft/Right
- **Tongue**: tongueOut

They are mapped automatically from the standard VRChat/MMD BlendShape names (vrc.blink, まばたき, あ, い, う and so on).
With automatic mapping, a BlendShape is not generated when the avatar has no corresponding shape key (part of the mouth can be filled in by [procedural generation](docs/mouth.md)).
Few avatars have shape keys such as `EyeUp_L` or `目上` for gaze (Eye Look), so in most cases it has to be set up by hand with custom mappings.
The shape key names that correspond to each ARKit name can be checked in "Auto Mapping List (Reference)" in the inspector.
Only `mouthPucker` is not generated automatically because it easily breaks the shape of the mouth. The reason and the background are in [docs/mapping.md](docs/mapping.md).

## Documents

The details of how to use the tool are in `docs/`.

- [Detailed usage](docs/usage.md): settings, custom mappings, NDMF preview, and use with tools that fix edited expressions
- [Names and versions of the generated BlendShapes](docs/blendshapes.md): versions of the automatic mapping, output naming, and UE-only shape keys
- [Blendshapes Set for native face tracking (experimental)](docs/native-face-tracking.md): writing to the Avatar Descriptor, and use with AAO: Avatar Optimizer
- [Procedural mouth shapes and mouth cancellation](docs/mouth.md): generating mouth shapes that have no shape key, and cancelling out a BlendShape that is always applied
- [Mapping details](docs/mapping.md): how custom mappings are matched, the v2 mapping table, and the table for Unified Expressions names
- [Update check and reinstalling](docs/update-check.md): how the update works, and the steps for reinstalling by hand
- [Troubleshooting](docs/troubleshooting.md): when components become Missing Script after an update

## Development

Information for developers is in `docs/`.

- [Code reading guide](docs/code-reading.md): the overall structure of the code and where to start reading
- [Development environment and running tests](docs/development.md): where the tests are and how to run them locally
- [Distribution packages](docs/packaging.md): the layout of the release zip and why the GUIDs are fixed
- [Running tests in CI](docs/ci.md): tests and checks for each PR, and setting up the Unity license

## License

MIT License

## Author

kairox ([@limit7412](https://github.com/limit7412))
