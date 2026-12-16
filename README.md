[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Metadata.DiskImages?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Metadata.DiskImages?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.DiskImages/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Metadata.DiskImages/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.DiskImages/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Metadata.DiskImages/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.DiskImages/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# Disk Images

A disk image is a single file that copies the contents of a disc or a virtual machine disk. This plugin lets SkyCD look inside those files while you scan, so the folders and files they hold appear in your catalog. SkyCD never mounts an image and never changes it; the plugin only reads.

## What this plugin supports

When SkyCD scans a folder with metadata providers enabled, the plugin opens each supported image, lists what is inside, and hands every file to SkyCD for inspection. Each file is read through temporary storage one at a time and deleted after use. The files appear in the catalog under the image entry with their name, size and last write time, and the details the metadata providers find appear on each file's Properties page (Alt+Enter).

### Optical disc images

The plugin reads the ISO 9660 file system inside each image, with Joliet long file names:

- [ISO 9660](https://ecma-international.org/publications-and-standards/standards/ecma-119/) disc images (`.iso`), including UDF discs
- [Nero](https://www.nero.com/) disc images (`.nrg`)
- [PowerISO](https://www.poweriso.com/) Direct Access Archive (`.daa`), which stores its contents compressed
- [BIN/CUE](https://en.wikipedia.org/wiki/Cue_sheet_(computing)) disc images (`.cue` with a companion `.bin`); audio tracks are skipped and the first data track is read
- [CloneCD](https://en.wikipedia.org/wiki/CloneCD_Control_File) disc images (`.ccd` with a companion `.img`)
- [Media Descriptor](https://en.wikipedia.org/wiki/Media_Descriptor_File) disc images (`.mdf` with a companion `.mds`)

### Virtual machine disks

The plugin reads the file system inside each disk. Apple images also read HFS+; the others read FAT, NTFS and EXT:

- Apple disk images (`.dmg`) made with [Disk Utility](https://support.apple.com/guide/disk-utility/create-a-disk-image-dskutl11888/mac)
- [QEMU](https://www.qemu.org/) images (`.qcow2`)
- [VirtualBox](https://www.virtualbox.org/) disks (`.vdi`)
- Microsoft virtual hard disks (`.vhd`, `.vhdx`), per the [VHDX format specification](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-vhdx/)
- [VMware](https://www.vmware.com/) disks (`.vmdk`), per the [VMDK format description](https://en.wikipedia.org/wiki/VMDK)

## Not supported and limits

- Encrypted images are not read: password-protected DAA, encrypted DMG, encrypted QCOW2 and encrypted VDI.
- Segmented DMG files are not read.
- QCOW2 images that use zstd compression or external data files are not read.
- Snapshot and differencing disks that need a parent image are not read: VDI snapshots, and parent chains deeper than 8 levels in QCOW2 and VHD/VHDX. A parent file must sit in the same folder as the image.
- VMDK extent files must sit in the same folder as the image.
- DAA images are read only at version 0x100.
- VirtualBox disks are read only from version 1.2 on, with 512-byte sectors.
- At most 100,000 files are listed per image, and a file above 256 MiB is skipped. DAA images are listed without limits.
- BIN/CUE, CCD, MDF and the virtual machine disks stop after 1 GiB of listed files; ISO, NRG and DAA images have no total-size budget.
- Very deep folder trees are cut off at a fixed depth.
- The plugin reads only. It never writes to an image and never extracts a whole image to disk.
- Damaged or crafted images produce no entries and no error; indexing continues.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "Disk Images" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.Metadata.DiskImages` package from the [releases page](https://github.com/SkyCD/SkyCD.Plugin.Metadata.DiskImages/releases). Package files are named like `SkyCD.Plugin.Metadata.DiskImages.0.1.5.nupkg`.
2. Extract it and copy the plugin files into a new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**). The `lib` folder of the package holds the plugin assembly and the runtime libraries it needs.
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Metadata.DiskImages/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK. Restore requires access to the [SkyCD GitHub Packages feed](https://nuget.pkg.github.com/SkyCD/index.json); the plugin references SDK packages only, so no host checkout is needed.
- Build and test, per project (the repository has no solution file):

      dotnet build src/SkyCD.Plugin.Metadata.DiskImages/SkyCD.Plugin.Metadata.DiskImages.csproj -c Release
      dotnet test tests/SkyCD.Plugin.Metadata.DiskImages.Tests/SkyCD.Plugin.Metadata.DiskImages.Tests.csproj -c Release

- Format gate, per project: `dotnet format <project file> --verify-no-changes`.
- The tests combine small checked-in image fixtures with synthetic images built in memory.

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses.