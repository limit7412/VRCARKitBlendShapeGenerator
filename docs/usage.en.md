# Detailed usage

[日本語](usage.md) | English

Following the basic usage in the [README](../README.en.md#usage), this page covers the settings, custom mappings, the preview, and use together with other tools.

## Settings

| Item | Description |
| ---- | ---- |
| **Target Renderer** | The target SkinnedMeshRenderer (when empty, Body/Face/Head is detected automatically. If none is found under the object the component is on, the search continues under the avatar root) |
| **Intensity Multiplier** | Strength multiplier applied when generating (0.5 to 1.5 recommended) |
| **Enable Left Right Split** | Splits shapes into left and right by the X coordinate of the vertices (blinks and so on are generated separately for each side). When OFF, the Side of custom mappings is also ignored and they apply to both sides |
| **Blend Width** | Width of the gradient for the left-right split (the range near the center where left and right are blended, 0.001 to 0.1. It is the width from the center to one side in mesh-local coordinates, so the whole gradient is twice the value) |
| **Overwrite Existing** | Overwrites existing ARKit BlendShapes |
| **Mapping Version** | The version of the table used for automatic mapping. Newly added components use v2, and components that existed before the update stay on v1. See [Versions of the automatic mapping](blendshapes.en.md#versions-of-the-automatic-mapping) for the difference |
| **Mouth Open Limit** | Upper limit of how far the mouth opens (0.1 to 1). The jawOpen made by automatic mapping is generated at this ratio of the source shape key, so the mouth does not open too far even when the tracker value reaches its maximum. mouthClose of v2 uses the same ratio. It does not apply to custom mappings or existing shape keys. Newly added components use 0.8 (80%), and components that existed before the update stay at 1 |
| **Output Naming** | The naming scheme of the generated BlendShapes (default: ARKit). Unified Expressions and Both are options for VRChat's native face tracking; see [Output naming](blendshapes.en.md#output-naming) |
| **Also Generate UE-Only Blend Shapes** | Also generates BlendShapes for the Unified Expressions keys that have no ARKit counterpart (default: off). It only takes effect when Output Naming is Unified Expressions or Both. See [UE-only shape keys](blendshapes.en.md#ue-only-shape-keys) |
| **Use Pupil-Only Shape Keys If Present** | When the mesh has shape keys that move only the pupils, they are used as the source of `EyeConstrict` and `EyeDilation` in preference to the ones that scale the whole iris (`瞳小`, `瞳大`) (on for newly added components, off for components from before the update). Only used while Also Generate UE-Only Blend Shapes takes effect. See [Pupil shape keys](blendshapes.en.md#pupil-shape-keys) |
| **Constrict Shape Key** / **Dilation Shape Key** | The shape keys that shrink and enlarge only the pupils. Left empty, names such as `eye_pupil_small` and `pupil_big` are searched. Specify them for an avatar that uses other names |
| **Pupil-Only Constrict Intensity** / **Pupil-Only Dilation Intensity** | Intensity of the constriction and dilation made from pupil-only shape keys (both 0 to 1, default: 1), as a ratio of the source shape key |
| **Pupil Constrict Intensity** / **Pupil Dilation Intensity** | Intensity of the constriction and dilation made from shape keys that scale the whole iris (`瞳小`, `瞳大`) (both 0 to 1; 0.3 for newly added components, 1 for components from before the update). They are generated at this ratio of the source shape key, so the eyes do not move too far when the tracker value reaches its maximum. Custom mappings and existing shape keys are not affected. See [Pupil intensity](blendshapes.en.md#pupil-intensity) |
| **Write Native FT Blendshapes Set** | At build time, writes a Blendshapes Set for VRChat's native face tracking to the Avatar Descriptor (default: off). See [Blendshapes Set for native face tracking (experimental)](native-face-tracking.en.md) |
| **Enable Procedural Mouth Shapes** | Generates the mouth BlendShapes that cannot be made from existing shape keys by moving vertices (default: off) |
| **Procedural Mouth Intensity** | Deformation multiplier for procedural generation (0.1 to 2.0) |
| **Enable Mouth Cancellation** | Bakes a component that cancels the specified BlendShapes into the generated mouth BlendShapes (default: off) |
| **Mouth Cancellation Strength** | Overall multiplier of the cancellation amount (0.0 to 1.0) |
| **Custom Mappings** | Manually specifies BlendShapes that cannot be mapped automatically |
| **Debug Mode** | Outputs debug logs |

When Target Renderer is empty, a SkinnedMeshRenderer directly under the component named `Body` / `body` / `Face` / `face` / `Head` / `head` is preferred, and if none is found, the first SkinnedMeshRenderer among the object itself and its descendants is used.
Both searches include inactive objects.
This search order is shared by the build, the preview and the inspector.

## Custom mappings

When automatic mapping cannot handle a BlendShape, you can specify it manually with a custom mapping.

1. Expand the Custom Mappings section
2. Add a new mapping with the "+" button
3. Specify the ARKit name (for example `eyeBlinkLeft`) and the source BlendShape
4. Adjust Weight and Side (left/right filter) as needed

The source BlendShape name is matched exactly against the shape key name (case and leading or trailing spaces are significant).
The details of Side, how to keep a specific BlendShape from being generated, and how duplicate mappings of the same name are detected are in [mapping.en.md](mapping.en.md).

## NDMF preview

With the NDMF preview you can check the generated result in real time.

1. Open Tools > NDM Framework > Configure Previews from the Unity menu
2. Enable the preview of "Kx VRC ARKit BlendShape Generator"
3. Check the generated BlendShapes in the Scene view

The "NDMF Preview" ON/OFF button in the component's inspector switches the same setting.

"Preview" in the inspector has a slider for each shape key to check its shape.
The list is divided by naming scheme, with ARKit names (`jawOpen` and so on) and Unified Expressions names (`JawOpen` and so on) in separate groups.
Shapes that will be generated and shapes already on the mesh go in the same group.
Shapes with neither kind of name go under "Other (Custom)" when they are generated by custom mappings, and under "Original BlendShapes" otherwise.

"Test Expressions" sets values on several keys at once.
With face tracking, a smile moves the mouth corners, the cheeks and the eyes together, so moving one slider at a time does not reveal the breakage that occurs when they are applied together (eyes closing too far, the mouth opening too far, tilted brows).
Besides the combinations that occur often, such as smiles, speech and emotions, there is an item that applies every mouth key, for checking the upper limit.
"Pupil constrict" and "Pupil dilation" move only the pupil keys to their maximum, on both sides at once, and are for settling on the upper limit with Pupil Constrict Intensity and Pupil Dilation Intensity.
"Bright place" and "Dark place" add eyelid movement to the pupil keys. A bright place constricts the pupils and narrows the eyes (`eyeSquint`); a dark place dilates the pupils and opens the eyes slightly (`eyeWide`). How much of the pupil is visible changes with how far the eyelids are open, so use these to check that the chosen intensity looks natural in ordinary use.
The pupil keys have only Unified Expressions names, so they go to the same shape keys whichever "Apply To" is chosen.
A "Test Expressions" slider is the strength of the expression and sits in the same list as the other sliders. The values applied at maximum are shown in the tooltip of the expression name.
When several expressions are moved together, the values for the same key are added (capped at 1). Values set with individual sliders on keys the expressions do not touch are kept.
When both ARKit names and Unified Expressions names exist, choose which to apply to with "Apply To" (applying to both would double the same shape).
The values are not tracker measurements. They are rough figures chosen by assuming which keys move together for each expression.

## Use with tools that fix edited expressions

This tool can be used together with NDMF tools that fix, at build time, shape keys broken by expression edits.
Generation uses the fixed shape keys, so the fixes to blinks and the mouth are reflected in the ARKit BlendShapes too.
The following two have been confirmed to work.

- [Avatar Blink Fix](https://lemoneru.booth.pm/items/7074770) 3.0 series (both the cancelling fix and the bake fix)
- [Face BlendShape Fix](https://github.com/Tr1turbo/FaceBlendShapeFix)

While Avatar Blink Fix is previewing, a shape key named `---Avatar Blink Fix---` appears in the list of source BlendShapes.
It is a marker that the mesh has been fixed and has no deformation, so do not choose it as a source.
While the Avatar Blink Fix preview is stopped, only this tool's preview is generated from the shape before the fix. The build generates from the fixed shape.

The Face BlendShape Fix preview does not rewrite the original shape keys; it adds shape keys for checking under different names.
This tool's preview is therefore generated from the shape before the fix and does not match the build result, which is generated from the fixed shape.
To see the shape with the fix applied, check the build result.
