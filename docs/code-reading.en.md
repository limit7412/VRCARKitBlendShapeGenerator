# Code reading guide

[日本語](code-reading.md) | English

This guide gives the overall structure and the entry points for people reading this repository for the first time.
How to use the features is in `README.en.md` and [usage.en.md](usage.en.md), and how to run the tests is in [development.en.md](development.en.md), so this guide covers the structure and the flow of processing.

## What this package does

It is an [NDMF](https://ndmf.nadena.dev/) plugin that generates the ARKit BlendShapes used for face tracking from the existing shape keys of a VRChat avatar (blink, あ, い, う and so on).
Generation runs on two paths.
The real one is at avatar build time (upload time), where BlendShapes are written to a copy of the mesh and the renderer is switched to it.
The other is the NDMF preview, where the same generation is applied to a proxy mesh in the scene so that the result can be checked beforehand.
Both paths go through the same generation logic.

## Layers

The directories correspond directly to the layers.

- **`Runtime/`**: The component that holds the settings (`ARKitBlendShapeGeneratorComponent`) and the resolution of the target renderer (`TargetRendererResolver`).
  The component is removed during the build, so nothing remains on the avatar at runtime
- **`Editor/Handler/`**: The connection points to NDMF.
  The build entry point, the preview, the automatic exclusion of duplicate components, and the menu that creates an object with the component from the Hierarchy context menu.
  `FaceTrackingSetMapping`, which exposes the mapping table to another package (Kx VRC NativeFT Manager), and `UnifiedExpressionsConversion`, which converts ARKit-named shape keys to UE names, are also here. The Manager calls them through reflection, so the type names and method signatures must not change
- **`Editor/UseCase/`**: The bridge between the entry points and the domain.
  Selecting what to process and assembling the Infra implementations
- **`Editor/Domain/`**: The generation logic itself.
  Meshes are read and written through `IMeshRepository`, with no direct dependency on `UnityEngine.Mesh`
- **`Editor/Infra/`**: Unity implementations of the abstractions defined by Domain (`UnityMeshRepository` and so on) and the parts that touch editor APIs.
  The network request of the update check and the reading and writing of EditorPrefs (`UpdateCheck`), and the query for the installation type (`PackageLocation`), are also here
- **`Editor/Presentation/`**: The inspector UI
- **`Editor/Localization/`**: Text management with NDMF's localization mechanism (Japanese and English `.po` files)
- **`Tests/Editor/`**: EditMode tests

Dependencies point from the outside (Handler, Presentation) through UseCase to Domain, and Infra implements Domain's abstractions and is injected from the outside.

```mermaid
graph TD
    Presentation["Editor/Presentation<br/>(inspector UI)"]
    Handler["Editor/Handler<br/>(NDMF connection points)"]
    UseCase["Editor/UseCase<br/>(bridge)"]
    Infra["Editor/Infra<br/>(Unity implementations)"]
    Domain["Editor/Domain<br/>(generation logic)"]
    Runtime["Runtime<br/>(settings component)"]

    Presentation --> UseCase
    Handler --> UseCase
    UseCase --> Domain
    UseCase --> Infra
    Infra -- implements abstractions --> Domain
    Domain --> Runtime
```

An arrow shows the direction of a reference (from the referencing side to the referenced side).
The diagram shows only the main dependencies of the generation process, and in some places an outer layer directly references a layer further down in the diagram.
For example, the preview in Handler uses `CustomMappingValidation` and `PreviewSettingsSnapshot` of Domain and the shared state in Infra, and Presentation directly uses `AutoMappingTables` (the accessor for each version of the mapping table) and `AutoMappingSummary` of Domain for the automatic mapping list.
The rule is that references point inward (downward in the diagram); Domain and Runtime never reference the outer layers.
`Editor/Localization/` is used by several layers (Handler, UseCase, Domain and Presentation) to look up text, so it is left out of the diagram.

Domain is separated from `UnityEngine.Mesh` so that the tests of the generation logic can run without Unity meshes.
The tests swap in the in-memory implementation in `Tests/Editor/FakeMeshRepository.cs`.

## Flow of processing

### At build time

The entry point is `Editor/Handler/ARKitBlendShapeGeneratorPlugin.cs`.
It is registered to run in NDMF's Transforming Phase, after Avatar Blink Fix and before Modular Avatar.
Generation copies the deformation of existing shape keys, so unless it runs after the tools that fix shape keys broken by expression edits, the ARKit BlendShapes come out broken as well.
The cancelling fix of Avatar Blink Fix runs in Transforming, so a pass left in Generating could not come after it.
Face BlendShape Fix runs in Generating, so the phase order alone puts it first.
It is placed before Modular Avatar so that the shape keys are in place before the animations, including Jerry's Templates (an MA prefab), are merged.

1. The components in the avatar are collected and narrowed down to one with `GenerateBlendShapesUseCase.SelectPrimaryComponent` (one directly on the avatar root is preferred)
2. `GenerateBlendShapesUseCase.ExecuteForBuild` validates duplicate custom mappings, resolves the target renderer, copies the mesh, generates into the copy and then switches the renderer to it
3. When `Write Native FT Blendshapes Set` is on, `GenerateBlendShapesUseCase.PlanFaceTrackingBlendshapesSet` decides the Set assignments and stores them in the NDMF build context (`ctx.GetState`)
4. The component is deleted whether or not generation succeeded (so that the optimization tools late in the build do not detect it as an unknown component)
5. `WriteFaceTrackingBlendshapesSetPass` passes the stored assignments to `GenerateBlendShapesUseCase.WriteFaceTrackingBlendshapesSet`. `FaceTrackingDescriptorWriter.Write` adds the Set, registers the mesh in Face Tracking Meshes and enables face tracking

The write in step 5 is a separate pass from steps 1 to 4.
This pass is registered to run after Modular Avatar.
With "Clear base avatar configuration" enabled, `MA Native Facial Tracking` of Modular Avatar empties the Sets and Face Tracking Meshes of the Descriptor before appending its own configuration, so a Set written before that would be lost.
NDMF's ordering constraints are attached per sequence, so within one plugin the generation can be placed before Modular Avatar and the write after it.
In a project without Modular Avatar there is no constraint that orders the two sequences, so the generation pass has a `BeforePass` that directly specifies that it comes before the write.

### The generation engine

The core of generation is `Generate` in `Editor/Domain/BlendShapeGenerationEngine.cs`.
The file is about 1500 lines long, but the `Generate` method itself is only the skeleton, so reading it first gives the overall order.

1. Collect the custom mappings (`CollectCustomMappings`).
   They take precedence over automatic mapping, and the ARKit name of an enabled definition with a source is excluded from the automatic side
2. Collect the automatic mappings (`CollectAutoMappings`).
   They are decided by matching against the VRChat/MMD names held by `ARKitMappingTable`
3. When the output naming is not ARKit, add the ARKit shape keys already on the mesh to the plan as conversion sources (`CollectExistingArkitConversions`).
   They take precedence even when automatic mapping has planned the same name, and yield to custom mappings
4. Build the mouth cancellation delta (`BuildMouthCancellationDelta`)
5. Make the write plan (shapes to overwrite are replaced in their original position, and the others are appended at the end).
   The plan still uses ARKit names, and here `OutputBlendShapeNameTable` expands them into output names.
   Outputs that split into left and right or upper and lower get per-vertex factors from `OutputMask`, which are multiplied into the finished delta
6. Add procedural generation to the plan (`CollectProceduralShapes`).
   It is the fallback for what could not be generated from shape keys, adding in order the shapes made from the mouth region and the shapes made by detecting the tongue from a tongue-out shape key.
   The actual deformations are in `ProceduralMouthShapeGenerator` for the mouth and `ProceduralTongueShapeGenerator` for the tongue.
   However, the ARKit name of an enabled custom mapping with a source is excluded even when its generation failed, to respect the user's setting
7. Write everything together (`WriteBlendShapes`)

The delta (per-vertex displacement) of each generated BlendShape is not created at the planning stage; it is materialized one at a time just before writing.
This structure avoids holding memory for the number of generated shapes times the number of vertices all at once, and comments in the code explain the reasons for design choices like this.
The exception is the mouth cancellation delta, which is shared data baked into several shapes, so it is built before planning and kept until writing finishes.
Also, when the target mesh itself doubles as the source and is overwritten, the source deltas can no longer be read after the rebuild, so everything is materialized first (this does not happen on the normal UseCase path, which passes a copy; it applies only when `Generate` is called directly).

### In the preview

`Editor/Handler/ARKitBlendShapeGeneratorPreview.cs` implements the preview as an NDMF `IRenderFilter`.
It generates into a copy of the proxy mesh with `GenerateBlendShapesUseCase.GenerateInto`, the same as the build.

Most of this file is the control of when to regenerate.
`PreviewSettingsSnapshot` classifies setting changes by kind of difference (a structural change, or a continuous change such as a slider).
Continuous changes arrive every frame, so `PreviewRebuildDebouncer` (calculating the time to run) and `PreviewRebuildScheduler` (the connection to editor updates) defer regeneration.
The deferral is controlled by two times: it runs once `IdleDelaySeconds` (0.1 seconds) have passed since the requests stopped, and even while requests continue it is cut off and run at `MaxDeferSeconds` (0.4 seconds) from the first request.
The upper limit keeps the preview following at a fixed interval during a long drag, instead of waiting indefinitely for the value to settle.

### The inspector

`Editor/Presentation/ARKitBlendShapeGeneratorEditor.cs` is the custom editor.
Besides the settings UI, it has the display of the automatic mapping list (`AutoMappingSummary` assembles it from the mapping definitions) and the preview playback that moves generated shapes with sliders.
The preview playback writes weights to `ARKitBlendShapeGeneratorPreviewState` (editor-wide shared state based on `PublishedValue`), and the preview node applies them to the proxy every frame.
The groups of the list (ARKit names or Unified Expressions names) are held by `PreviewShapeGroups`, and the test expressions that set values on several keys at once by `PreviewTestExpressions`.

### Update check

The top of the inspector shows a notice of whether a newer version has been published.
`UpdateCheck` queries the GitHub releases, and the check is on by default.
It checks at most once a day, and on failure it silently waits for the next opportunity.
Users who do not want the request can turn it off in Preferences > ARKit BlendShape Generator.

The wording of the notice depends on the installation type.
To determine the type, `PackageLocation` asks Unity for the location of the asmdef, and `PackageInstallation` interprets that path.
Under `Packages/` it is treated as the VPM version, and under `Assets/` as the booth version.
Users can move the folder of the booth version, so the starting point is the location of the asmdef rather than a fixed path (the same idea as the search for translation files in `Localization`).

Files are not replaced in the VPM version because VCC/ALCOM manages the version in `vpm-manifest.json`.
If only the contents were replaced from here, its record would disagree with what is actually installed.

### Repairing broken script references

The VPM zips up to 0.3.0 did not contain `.meta` files, and the GUID of the script changed on every install (the background is in [packaging.en.md](packaging.en.md)).
After updating from such a version, the components already placed still point to the old GUID and become Missing Script.
`MissingScriptRepairStartup` compares the script's GUID at load time with the one from the previous check, and examines the prefabs and scenes under `Assets/` only when it has changed.

The old GUID differs per project, so the targets cannot be decided by the GUID value.
`MissingScriptReferences` treats as a target any MonoBehaviour whose referenced asset is missing and which has all the fields common to every version from 0.1.0 to the present.
`MissingScriptRepairer` reads and writes the files and queries the AssetDatabase, and the only thing rewritten is the GUID on the `m_Script` line.

Since this rewrites the user's files, the findings are shown and consent is obtained before rewriting.
The GUID that has been examined is kept in `EditorUserSettings`, and if the user declines, they are not asked again on every load.
After that, the repair can be run from the menu (Tools > Kx VRC ARKit BlendShape Generator > Repair Missing Components).

## Where to start reading

Reading in the following order makes it harder to get lost.

1. `README.en.md` and [usage.en.md](usage.en.md): get to know the features and settings.
   The branches in the generation logic reflect the feature specification, so their intent cannot be read without knowing the specification first
2. `Runtime/ARKitBlendShapeGeneratorComponent.cs`: the list of settings.
   Every setting the user can adjust is here, and the remaining inputs, such as the mesh and the automatic mapping definitions, are assembled by the UseCase and passed to the engine
3. `Editor/Handler/ARKitBlendShapeGeneratorPlugin.cs` and `Editor/UseCase/GenerateBlendShapesUseCase.cs`: the path from the entry point to generation
4. `Generate` in `Editor/Domain/BlendShapeGenerationEngine.cs`: the skeleton of generation.
   Go down into the corresponding private method for the details of each step when you need them

From there it depends on your purpose.
Read `ARKitMappingTable` for the mapping correspondence, `ARKitBlendShapeGeneratorPreview` and `PreviewRebuildDebouncer` for the control of preview regeneration, and `ARKitBlendShapeGeneratorEditor` for the UI.

Starting from the tests is another option.
Each test in `Tests/Editor/` also serves to pin down the specification of a feature.
The tests of the generation engine use `FakeMeshRepository`, so you can follow the generation logic running without Unity meshes.

## Things worth knowing before you read

- **Resolving the target renderer**: `TargetRendererResolver` is the only resolution logic, and the build, the preview, the inspector and the automatic setting on Reset all go through it.
  If the search order differed between paths, the preview and the build would target different meshes.
  When unset, it searches under the object the component is on, and if nothing is found, under the avatar root with the same rules.
  This is so that a component on an empty object placed as a child of the avatar selects the same mesh as one on the avatar root
- **Validating duplicate custom mappings**: The validation that aborts generation is done in three places: the build entry point, the preview, and inside the generation engine.
  The engine does not assume that its caller has validated and checks by itself.
  In addition, the inspector shows an error during editing with the same check (`CustomMappingValidation`)
- **Warning about duplicate components**: `DisallowMultipleComponent` only prevents duplicates within one GameObject, so `DuplicateComponentGuard` detects duplicates per avatar through an `OnValidate` hook and warns. It does not delete anything. The build processes only the selected one.
  At build time, too, `SelectPrimaryComponent` narrows them down to one
- **Outbound request of the update check**: This is the only request that leaves the Editor, and it is on by default.
  The choice to turn it off is kept in `EditorPrefs` and can be changed in Preferences > ARKit BlendShape Generator
- **Text**: Strings shown to the user on the Editor side are not written directly; they are looked up with `Localization.S(key)`.
  The text itself is in `Editor/Localization/*.po`.
  The exception is `[Header]` and `[Tooltip]` of the Runtime component: the Runtime side cannot reference `Localization`, which is in the Editor assembly, so it directly holds English text for when the custom editor is disabled
