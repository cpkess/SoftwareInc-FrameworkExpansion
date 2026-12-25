# BetaSteam 2.0.8 validation matrix

Status: static inspection only. No compiler or game runtime was available during implementation. The provided save header reports Beta Steam 2.0.7; no save was edited. The complete Managed archive had 87 files and passed CRC checking; no Harmony assembly was present. Game files and save data are excluded from the repository.

Baseline game assembly MVID: 6636b8ef-8608-4adf-b8c3-3135bf735494
Assembly-CSharp SHA-256: 9a0dd0666596a9e4f9fc0ce073568b85e1a1b10bbc3d1fa740e36631a9b40faa

| Test | Expected | Status |
|---|---|---|
| Built-in C# compilation | No errors | Not run |
| Mod activation | Logs MVID, shows panel | Not run |
| Owned framework enumeration | Only player-owned frameworks | Not run |
| Feature availability | Uses canonical catalog and native unlock check | Not run |
| Native task start | Real work item; zero initial progress | Not run |
| Team work | Assigned staff increase progress | Not run |
| Duplicate update | Start blocked | Not run |
| Cancellation | No framework mutation | Not run |
| Completed release | New coverage entry; same ID, owner, techs | Not run |
| New product design | Newly added feature reusable | Not run |
| Completed save/reload | Coverage persists | Not run |
| Save from 2.0.7 opened in 2.0.8 | No migration issue | Not run |
| Mid-task save/reload | Explicitly unsupported, no auto-release | Not run |
| Multiplayer | UI disabled | Not run |
| Different assembly MVID | Experimental writes unavailable | Not run |

## Source-informed implementation
Static metadata and method-body inspection established the native update constructor, FeatureProgress constructor, code/art completion flags, task registration, task completion, and coverage calculation. Native framework Update only changes technology and update metadata. The pilot stages a native task using full feature effort, and commits the new coverage dictionary only after native Finish reports Done. The native Finish button bypasses mod release, so do not use it for pilot tasks. No method bodies or game binaries are redistributed.
