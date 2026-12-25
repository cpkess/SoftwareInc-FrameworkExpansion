# Beta 2 compatibility

Inspection of a user-supplied Beta 2 managed assembly confirmed the following metadata. No game binaries or decompiled method bodies are distributed. Exact Steam build number is not yet known.

- ModBehaviour exposes OnActivate and OnDeactivate (not OnActive).
- SoftwareFramework has ID, Owner, Type, Category, Features, TechLevels, Release, LastUpdate, Updated and Income fields.
- SoftwareFramework.Update and ActuallyUpdate each accept two arguments; the first has the same signature as TechLevels, not Features. This suggests the existing update path is technology-focused; verify method behavior before using it.
- SoftwareUpdate has a six-argument constructor whose first argument is SoftwareFramework, followed by a technology dictionary and four other arguments. It has HasWork, DoWork, Finish and ActualFinish methods. It is a candidate native work task, not yet a verified feature expansion hook.
- FrameworkWindow has a Show overload accepting SoftwareFramework, and a separate selection overload. UpdateWindow holds a framework reference and technology panel.
- NetworkMessaging has framework add, update, transfer and payment methods. Multiplayer is explicitly unsupported until synchronization is implemented.

## Compatibility policy
Target Beta 2 first; avoid dependence on fixed metadata tokens or hard-coded offsets. Identify capabilities by type and member signatures at activation, log assembly identity and MVID, and fail closed on missing or changed members. Never assume a matching signature establishes semantic compatibility. Verify changes with a disposable save for each supported beta build. Older branches are not yet tested. Do not publish game DLLs.

## Remaining work
Inspect native update registration and completion behavior, feature catalog and serialization, and implement native UI and a transactional feature release adapter. The current diagnostic probe is read-only; the expansion rules model is not connected to the game. Neither compilation nor in-game operation has been verified.
