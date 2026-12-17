# Third-party software in clims-milk

`clims-milk` itself is MIT licensed (`LICENSE`). The Windows download also contains the software below. The full licence texts of the libraries from MSYS2 are in `licenses/`.

## Separate libraries (DLLs)

Prebuilt by [MSYS2](https://www.msys2.org/), unmodified. Each can be replaced with another compatible build: put it in place of the DLL.

| Library | Files | Licence | Source code |
|---|---|---|---|
| [projectM](https://github.com/projectM-visualizer/projectm) 4.1.8 | `native/libprojectM-4-4.dll`, `native/libprojectM-4-playlist-4.dll` | LGPL 2.1 or later | [release](https://github.com/projectM-visualizer/projectm/releases/tag/v4.1.8), [as built](https://repo.msys2.org/mingw/sources/mingw-w64-libprojectm-4.1.8-1.src.tar.zst) |
| [GLEW](https://glew.sourceforge.io/) 2.3.1 | `native/glew32.dll` | Modified BSD, MIT | [as built](https://repo.msys2.org/mingw/sources/mingw-w64-glew-2.3.1-4.src.tar.zst) |
| [GCC](https://gcc.gnu.org/) runtime 16.2.0 | `native/libstdc++-6.dll`, `native/libgcc_s_seh-1.dll` | GPL 3 or later with the GCC Runtime Library Exception 3.1 | [as built](https://repo.msys2.org/mingw/sources/mingw-w64-gcc-16.2.0-7.src.tar.zst) |
| [winpthreads](https://www.mingw-w64.org/) 14.0.0 | `native/libwinpthread-1.dll` | MIT and BSD 3-Clause | [as built](https://repo.msys2.org/mingw/sources/mingw-w64-winpthreads-14.0.0.r777.g38da246f8-2.src.tar.zst) |
| [GLFW](https://www.glfw.org/) 3.5.1 | `glfw3.dll` | zlib | [as built](https://repo.msys2.org/mingw/sources/mingw-w64-glfw-3.5.1-1.src.tar.zst) |

`cimgui.dll` comes from the ImGui.NET package: [cimgui](https://github.com/cimgui/cimgui), Copyright (c) 2015 Stephan Dilly, with [Dear ImGui](https://github.com/ocornut/imgui), Copyright (c) 2014-2024 Omar Cornut. Both MIT.

## Inside clims-milk.exe

- [.NET](https://github.com/dotnet/runtime) runtime and libraries, Copyright (c) .NET Foundation and Contributors. MIT.
- [Silk.NET](https://github.com/dotnet/Silk.NET), Copyright (c) 2019-2020 Ultz Limited, Copyright (c) 2021- .NET Foundation and Contributors. MIT.
- [ImGui.NET](https://github.com/ImGuiNET/ImGui.NET), Copyright (c) 2017 Eric Mellino and ImGui.NET contributors. MIT.
- [StbImageSharp](https://github.com/StbSharp/StbImageSharp). Public domain (Unlicense).

## MIT licence

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

## Not included: the presets

The presets and textures are downloaded on request from the projectM project: [Cream of the Crop](https://github.com/projectM-visualizer/presets-cream-of-the-crop) and the [MilkDrop texture pack](https://github.com/projectM-visualizer/presets-milkdrop-texture-pack). Most presets were never released under a specific licence; see the `LICENSE.md` of the preset pack.
