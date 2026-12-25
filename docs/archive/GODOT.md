# Godot Android prototype

Open `godot/project.godot` in the Godot version listed in `godot/VERSION` and press F6 with
`title.tscn` open, or F5 to run the project.

To install on a Galaxy A56, open the successful **Godot Android** workflow run in GitHub
Actions and download **long-century-godot-debug**. Unzip it and open
`long-century-godot-debug.apk` on the phone. Android may ask to allow installation from
the app that opened the file. This development build uses a separate package ID from
the JavaScript game. Builds use a temporary debug key, so installing a later build
may require uninstalling the previous Godot prototype.

For a local export, install the matching Godot export templates, JDK 17 and Android
SDK Build Tools 35.0.1. Set the JDK, Android SDK and debug keystore paths in Godot's
Android editor settings. From the repository root:

```sh
godot --headless --path godot --editor --import
godot --headless --path godot --export-debug Android /tmp/long-century-godot-debug.apk
```
