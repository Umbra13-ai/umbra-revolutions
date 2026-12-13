# Changelog

## November 2026 (Umbra's fork)

**Demeo 1.42:** mouse camera controls work again. The game's input handling changed in 1.42 and the non-VR mouse support stopped responding; it is adapted to the new input. This only matters when playing on a PC without a headset.

**BepInEx only; plain file name.** MelonLoader support has been removed, and the plugin is now `FreeCamera.dll` rather than `FreeCamera.BIE.dll`. Remove the old `FreeCamera.BIE.dll` (and any `FreeCamera.ML.dll`) from `BepInEx/plugins` before installing, or BepInEx loads the plugin twice.
