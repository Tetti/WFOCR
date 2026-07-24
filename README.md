# WFOCR

Simple .NET 8 WinForms OCR demo using Windows OCR (`Windows.Media.Ocr`).

## Features

- Open image from file dialog
- Drag & drop image onto window
- OCR recognized text output
- Bounding boxes drawn over detected text lines

## Requirements

- Windows 10/11
- .NET 8 SDK

## Build and run

```bash
dotnet restore
dotnet build
dotnet run
```

## Notes

`Microsoft.Windows.AI.Imaging` is primarily for imaging/pre-processing workflows.
OCR recognition in this sample is performed via `Windows.Media.Ocr`.
