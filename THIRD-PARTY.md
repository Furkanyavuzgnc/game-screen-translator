# Third-party parts

| Part | Used for | License |
|---|---|---|
| [Firefox Translations](https://github.com/mozilla/translations) en-tr model and vocabulary | Offline English → Turkish | [MPL-2.0](https://www.mozilla.org/MPL/2.0/) |
| [FreeDict](https://freedict.org/) eng-tur 0.3 | Word meanings | GPL-2.0 or later |
| [RapidOcrNet](https://www.nuget.org/packages/RapidOcrNet/4.2.0) and [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) models | Reading text | [Apache-2.0](licenses/Apache-2.0.txt) |
| [ONNX Runtime](https://github.com/microsoft/onnxruntime) | Running the reading models | [MIT](licenses/ONNXRuntime.txt), [notices](licenses/ONNXRuntime-ThirdPartyNotices.txt) |
| [SkiaSharp](https://github.com/mono/SkiaSharp) | Image handling | [MIT](licenses/SkiaSharp.txt), [notices](licenses/SkiaSharp-ThirdPartyNotices.txt) |
| [Clipper2](https://github.com/AngusJohnson/Clipper2) | Used by RapidOcrNet | [BSL-1.0](licenses/Clipper2.txt) |
| [.NET](https://github.com/dotnet/runtime) | Runtime bundled in the exe | [MIT](licenses/dotNET.txt), [notices](licenses/dotNET-ThirdPartyNotices.txt) |

The FreeDict file `EkranCeviri/assets/en-tr.tsv.gz` was converted from `eng-tur.tei` and shortened with
`tools/build_dictionary.py`. Dictionary copyright (C) 1999-2017 by its various authors.
The model files are unmodified.
