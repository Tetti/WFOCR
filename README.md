# WFOCR

Simple .NET 8 WinForms OCR demo with drag-and-drop image OCR and line bounding boxes.

## Features

- Open image from file dialog
- Drag & drop image onto window
- OCR recognized text output
- Bounding boxes drawn over detected text lines

## Requirements

- Windows 10/11
- .NET 8 SDK
- NuGet package restore access

## Packages

This project uses:

- `Tesseract` (NuGet)

## One-time setup

1. Restore packages:

```bash
dotnet restore
```

2. Download English trained data (`eng.traineddata`) from the official tessdata repository and place it in:

```text
./tessdata/eng.traineddata
```

At runtime the app expects `tessdata` next to the executable.

## Build and run

```bash
dotnet build
dotnet run
```

## Notes

- This repo was patched to avoid WinRT/Windows SDK registry dependency issues on some environments.
- If you want Windows OCR (`Windows.Media.Ocr`) again, we can add a separate branch once your machine has the required Windows SDK installed and detected.
