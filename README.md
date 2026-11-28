# Disk Images for SkyCD

Browse files inside supported optical disc and virtual disk images when you scan media.

## Install and use

Open **Options → Plugins → Browse** in SkyCD 3. Search for **Disk Images**, install it, and restart SkyCD. Scan or rescan the media you want the plugin to inspect.

## Supported formats

- [ISO 9660 disc images (`.iso`)](https://ecma-international.org/publications-and-standards/standards/ecma-119/)
- [Nero disc images (`.nrg`)](https://en.wikipedia.org/wiki/NRG_(file_format))
- [PowerISO Direct Access Archive (`.daa`)](https://www.poweriso.com/tutorials/what-is-daa-file.htm)
- [BIN/CUE disc images (`.cue` with companion `.bin`)](https://en.wikipedia.org/wiki/Cue_sheet_(computing))
- [CloneCD disc images (`.ccd` with companion `.img`)](https://en.wikipedia.org/wiki/CloneCD_Control_File)
- [Media Descriptor disc images (`.mds` and `.mdf`)](https://en.wikipedia.org/wiki/Media_Descriptor_File)
- [Apple Disk Image (`.dmg`)](https://support.apple.com/guide/disk-utility/create-a-disk-image-dskutl11888/mac)
- [QEMU Copy-On-Write (`.qcow2`)](https://www.qemu.org/docs/master/interop/qcow2.html)
- [VirtualBox Disk Image (`.vdi`)](https://www.virtualbox.org/manual/ch05.html)
- [Virtual Hard Disk (`.vhd`, `.vhdx`)](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-vhdx/)
- [VMware Virtual Machine Disk (`.vmdk`)](https://www.virtualbox.org/manual/ch05.html)

## Run the tests

With the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source, run:

    dotnet test tests/SkyCD.Plugin.Metadata.DiskImages.Tests/SkyCD.Plugin.Metadata.DiskImages.Tests.csproj -c Release

## License

[MIT](LICENSE). The [original SkyCD notice](NOTICE-SkyCD-BSD-2-Clause.txt) applies to code extracted from SkyCD. Bundled dependencies retain their own licenses.
