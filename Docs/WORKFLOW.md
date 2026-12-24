# How we work

## Every day

- `main` always opens and plays. Work on a short branch (`feel/faster-dash`, `art/night-stage`), then merge it.
- Commit small and often. Start the message with what changed: `Shorten side cut wind-up to 0.11 s`.
- Tag a build people have played: `playtest-01`.
- Push at the end of every session. A repository only on one laptop is not a backup.

## Unity rules

- **Always commit `.meta` files** with the file they belong to. They hold the ID other assets point to. Losing one breaks references.
- Move and rename assets inside Unity, never in Finder.
- One person per scene at a time. Scenes are painful to merge, so put things in prefabs.
- Everyone uses the Unity version in `ProjectSettings/ProjectVersion.txt`. Upgrade on a branch, on purpose.
- Bought and downloaded assets go in `Assets/ThirdParty`, never in `_Project`. Record each licence there.
- Do not keep the project in a folder iCloud, Dropbox or OneDrive syncs.

## Large files

Models, pictures and sound go to Git LFS automatically (see `.gitattributes`). Run `git lfs install` once per computer before cloning or committing. GitHub includes a limited amount of LFS storage, so check usage once real art arrives.

## Merging scenes

Unity has a tool that understands scene files. Set it up once per computer, with your Unity version in the path:

```
git config merge.unityyamlmerge.driver "'/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/Tools/UnityYAMLMerge' merge -p %O %B %A %A"
```

## Tests

In Unity: **Window > General > Test Runner > EditMode > Run All**. GitHub also runs them on every push, without needing Unity.

If a test fails after you changed the feel on purpose, update the test in the same commit and say why.
