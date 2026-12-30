# Application icon

`heic-viewer.png` is the transparent PNG master derived from the image supplied by the project owner. The background was removed with the built-in image-editing tool, preserving the blue photo tile, yellow sun, mountains, and motion streaks.

The final built-in edit prompt and conversion notes are in [icon-edit-prompt.txt](icon-edit-prompt.txt).

`heic-viewer.ico` is the Windows icon used by both .NET projects. It contains 16, 20, 24, 32, 40, 48, 64, 128, and 256 pixel RGBA representations. The native app extracts its embedded icon for the title bar and task switcher. WiX uses the executable's embedded icon for its installed-app entry and shortcut.

To regenerate the ICO after replacing the transparent PNG (requires Pillow):

```powershell
python -c "from PIL import Image; Image.open('assets/heic-viewer.png').save('assets/heic-viewer.ico', format='ICO', sizes=[(s,s) for s in (16,20,24,32,40,48,64,128,256)])"
```
