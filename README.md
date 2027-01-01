# StoneLayout

StoneLayout helps stone fabricators photograph a physical template, trace its outline and preview the cut piece on a photograph of a slab. Move the outline across the stone to choose which veins appear on the finished surface. Share the preview with the customer before cutting.

**Preview release · Windows · Russian interface · One template per slab**

[Download the Windows build](https://github.com/vto83/StoneLayout/releases/latest/download/StoneLayout-Windows.zip) · [Russian guide](README.ru.md)

## Getting started

Install the .NET 11 Desktop Runtime for Windows. Extract the entire release ZIP into a folder and run StoneLayout.exe. Keep the DLL and JSON files beside the executable.

### 1. Digitize a template

Photograph the template against a contrasting, evenly lit background. Keep the camera parallel to the template and place a ruler in the same plane. Use a long, clearly visible reference distance.

1. Open the photo or capture an image from a compatible camera.
2. Enter the known reference length in millimeters and select its two endpoints. Recalibrate whenever the camera distance, zoom or image resolution changes.
3. Detect the outline. Adjust the brightness threshold, object polarity and minimum area if the wrong region is selected. The detector follows the outer boundary of the largest qualifying connected region.
4. Inspect corners and curves. Edit contour points as needed. Check a second known dimension before using the result.
5. Save a .tsp project to keep the template image, contour and calibration together.

### 2. Position the piece on stone

Photograph a rectangular slab straight on and crop to its four edges. Measure its actual width and height in the orientation shown in the photo.

Open **Раскладка на камне…** (Slab layout) and choose the slab photo. Enter **Ширина** (width) and **Высота** (height) in millimeters. The program scales the photograph to those dimensions. An incorrect crop or aspect ratio will distort the preview.

Drag to move the piece. Use **Угол** to rotate it in degrees or **По центру** to recenter it. Changing either slab dimension resets the position. Turquoise indicates that the outline fits within the rectangular bounds. Red indicates an overhang and disables PNG export.

Select **Сохранить PNG** before closing the layout window. The position, rotation and slab photograph are temporary.

## Choosing an output

| Output | Contents | Typical use |
| --- | --- | --- |
| TSP | Template photo embedded in JSON, contour points and calibration | Resume template editing |
| DXF / SVG | Template geometry in the original template frame | Review the outline in CAD |
| Layout PNG | Slab photo with the positioned outline, 3000 pixels on the longer side | Review vein placement with a customer |

The CAD exports do not include the placement chosen in the slab window. A TSP file can contain a customer photograph. Review it before sharing.

## Accuracy and limitations

The template scale is the known length divided by the pixel distance between the reference points. The layout converts each vertex to millimeters, rotates it around the center of the original bounding box and translates it to the selected position. Both axes use the same display scale.

The application does not correct perspective or lens distortion. The rectangular bounds check cannot detect chips, cracks, unusable areas or saw kerf. Internal cutouts require separate review. Verify critical dimensions, clearances and machine settings independently before fabrication. No production tolerance has been established.

### Manual acceptance check

Use a 600 × 400 mm rectangle and a 3000 × 2000 mm slab.

- At 0°, the rectangle should occupy one fifth of each slab dimension.
- At 90°, the displayed bounds should be 400 × 600 mm.
- Drag a corner beyond an edge. The outline should turn red and saving should be disabled.
- Recenter, export and compare the saved PNG with the displayed placement.

## Build from source

On Windows with the .NET 11 SDK, run these commands in PowerShell.

```powershell
git clone https://github.com/vto83/StoneLayout.git
cd StoneLayout
dotnet build StoneLayout.csproj -c Release -p:Platform=x64
dotnet run --project StoneLayout.csproj -c Release -p:Platform=x64
```

## Code map

StoneLayout extends TemplateScanner v2.1 and retains its C# namespaces and Windows Forms editing workflow.

| Path | Responsibility |
| --- | --- |
| Program.cs | Desktop entry point |
| Camera/CaptureDevice.cs | Camera integration |
| Core/CalibrationService.cs | Scale, correction and saved calibration |
| Core/ContourEngine.cs | Thresholding, component selection and outer contour tracing |
| Core/Models.cs and Core/ProjectService.cs | Measurements, geometry and project persistence |
| UI/Form1.cs | Template editing workflow and export commands |
| UI/StoneWindow.cs | Slab photo, transformations, boundary checks and PNG export |
| UI/OverlayRenderer.cs and UI/PropertiesPanel.cs | Drawing and measurement display |
| UI/AccuracyTestDialog.cs | Reference measurement check |
| Export/DxfExporter.cs | DXF generation |

## Roadmap

1. Save and reopen slab photographs and placements with the project.
2. Arrange multiple templates and detect overlap with configurable kerf allowance.
3. Mark damaged stone and trace irregular slab edges.
4. Match veins across adjacent pieces and estimate material yield.

For bug reports, include the Windows version, application version, expected dimensions and steps to reproduce. Use a synthetic example in public issues to protect customer data.
