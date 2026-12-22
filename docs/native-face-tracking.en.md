# Blendshapes Set for native face tracking (experimental)

[日本語](native-face-tracking.md) | English

VRChat's native face tracking only drives the "tracking key → shape key name" assignments written in the **Blendshapes Sets** of the Avatar Descriptor.
A shape key with the same name as a key is not bound automatically.
Auto Fill in the SDK, which fills in the assignments, looks at the mesh in the editor, so it cannot find this tool's output, which exists only during the build.

With `Write Native FT Blendshapes Set` on, the following happens at build time.

- One Blendshapes Set that holds, for each Unified Expressions tracking key, the assignment to the generated BlendShape is added to the Avatar Descriptor (if a Set of the same name already exists, it is replaced and a warning is shown)
- The target SkinnedMeshRenderer is added to **Face Tracking Meshes**
- Face tracking (Enable Face Tracking) and receiving all tracking keys (Use All Tracking Keys) are enabled on the Descriptor. With the latter off, the received keys are limited to eye look and blinking, and the mouth and cheek assignments written in the Set do not move
- The visemes already set in Lip Sync of the Avatar Descriptor (`vrc.v_aa` and so on) are copied to the viseme fields of the Set. This is done only when Lip Sync is in a mode that drives visemes with shape keys and its target is the same mesh

BlendShapes are generated before Modular Avatar runs, but the Descriptor is written after Modular Avatar.
With "Clear base avatar configuration" enabled, `MA Native Facial Tracking` of Modular Avatar empties the Face Tracking Meshes, Blendshapes Sets and Parameter Behaviors of the Avatar Descriptor before writing its own configuration.
This tool adds its data after that, so this tool's Set and target mesh remain.
The Sets and meshes written by `MA Native Facial Tracking` are kept as well, except that a Set with the same name as this tool's Set (`Kx VRC ARKit BlendShape Generator`) is replaced.

The viseme fields are used only when the Lip Sync mode is "Viseme Blend Shape Face Tracking".
In this mode, **Viseme Dampen** on the Descriptor can keep the mouth from opening too far when mouth tracking and voice lip sync overlap (this tends to happen on avatars where `jawOpen` and the "aa" viseme are made from the same shape).
This tool does not change the Lip Sync mode or Viseme Dampen. If the mode stays at the conventional "Viseme Blend Shape", copying the viseme fields does not change the behavior.

The assignments are decided from the names of the generated BlendShapes.
A Unified Expressions name is used when one was output, the ARKit name is used for keys that only have an ARKit name, and keys for which neither was generated are left blank.
For keys that Unified Expressions splits into left and right or upper and lower but this tool outputs as a single BlendShape (`LipSuckUpper`, `LipPucker` and so on), the same BlendShape is assigned to each of the split keys.
The table for each key is in [mapping.en.md](mapping.en.md).

**About the warning before upload.**
The SDK's pre-upload checks run against the avatar before the build, so Set assignments that refer to generated shapes are reported as "unresolved".
This warning does not block the upload.
In the build output the assignments are resolved, and they are reflected in the Face Tracking Operations performance rank.

The eye look (`EyeLook*`) and eyelid (`EyeClosed*`) assignments are used only when Eye Look and Eyelids of the Avatar Descriptor are set to Face Tracking.
Both settings change how the avatar looks, so this tool does not change them. If you keep using bone-based eye look and animated blinking, you can leave them as they are (the assignments other than the eyes are not affected).

With a VRChat SDK that does not support native face tracking (earlier than 3.10.6, including the 3.10.6 betas), nothing is written even when this setting is on.
Using it together with Jerry's Templates makes both the animator and native face tracking drive the same BlendShapes, so use only one of them.

When you use [Kx VRC NativeFT Manager](https://github.com/limit7412/VRCNativeFTManager) on the same avatar, you can leave this setting off.
NativeFT Manager's "Use the Generator component" setting (on by default) turns this setting on only on the build copy. The setting in the scene does not change.
Even on an avatar without this tool's component, as long as this tool is in the project, NativeFT Manager can build a Set from ARKit-named shape keys with the same table as this tool (a version of NativeFT Manager that supports this is required).
This setting is off by default so that, on avatars that keep using Jerry's Templates, the same BlendShapes are not driven twice.

### Use with AAO: Avatar Optimizer

When using AAO: Avatar Optimizer together, use AAO 1.9.21 or later.
AAO 1.9.21 and later treats the BlendShapes driven by the Blendshapes Sets and Parameter Behaviors of the Avatar Descriptor as in use, and rewrites the Set when it renames them.

AAO 1.9.20 and earlier does not look at references from Blendshapes Sets.
Trace and Optimize freezes and merges the BlendShapes for native face tracking as unused, and the Set assignments can no longer be resolved.
Earlier versions of this tool had a temporary workaround for this, which was removed once AAO itself added support.
