# Prebeta 1.5.23 implementation notes

The complete signed Windows client is distributed as the release ZIP. These files document the menu audio implementation and the final theme string repairs; they are not a standalone client build.

MusicController and MusicRuntime use authenticated-menu, focus and game state events. MusicNative uses one looping native Windows audio voice at 27% of the client master volume. InterfaceAudio handles the four menu action sounds separately. MusicWindowMonitor subscribes only to the owned engine process and silences audio on main-window hide, destruction or minimization. It performs no desktop input or periodic window polling.

EmbeddedAudio.cs is a template. Its key placeholders are intentional. Per-build audio resources and keys are not stored in Git. The distributed DLL authenticates and decrypts its embedded audio in memory; local encryption is not unextractable DRM.

theme-text.json records corrected UTF-8 strings. Only reversible encoding errors in nine UniversalApp module string pools were repaired; valid accents and other languages were preserved. Bytecode instruction bodies were unchanged. InExperience was unchanged by this repair. The UniversalApp SIGN and SIGU checks passed, including rejection of modified data.

The release also contains the current Home, game details, loading and friend-list changes from the installed development client. No server deployment is included. The installer was tested against the exact public Prebeta 1.5.20 Correction 1 package in an isolated directory; no real client or account is launched by those tests.
