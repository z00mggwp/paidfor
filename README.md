> **Note:** This project is no longer actively developed. The code and releases stay available.

# paidfor

[![CI](https://github.com/z00mggwp/paidfor/actions/workflows/ci.yml/badge.svg)](https://github.com/z00mggwp/paidfor/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/z00mggwp/paidfor)](https://github.com/z00mggwp/paidfor/releases/latest)

**You bought a 165 Hz screen. Is it running at 60?**

paidfor prints the receipt for your PC: what each part can do, and what you really get. When something is slower, it says how to fix it.

[Download paidfor.exe](https://github.com/z00mggwp/paidfor/releases/latest/download/paidfor.exe) (one small file, Windows 10 and 11). No installation, no administrator, no internet.

<img src="docs/window.png" width="540" alt="A receipt: the screen runs at 60 of 165 Hz, the memory at 2133 of 3600 MT/s, and the disk at 3.9 of 7.9 GB/s">

With [Scoop](https://scoop.sh):

```
scoop bucket add z00 https://github.com/z00mggwp/scoop-bucket
scoop install z00/paidfor
```

## What it finds

| Part | What goes wrong |
| --- | --- |
| Screen | Windows stays at 60 Hz after a new screen, cable or driver |
| Memory | XMP, EXPO or DOCP was never turned on in the BIOS |
| Graphics card | It is in the second long slot, which often has only 4 lanes |
| NVMe disk | It is in an older slot, or in one that shares its lanes |
| Network cable | A broken wire turns 1 Gbit/s into 100 Mbit/s |
| Processor | The power plan stops it below 100 % |

*Save as picture* saves the receipt, for example to ask for help in a forum. It has the names of the parts, but no serial numbers, user name or addresses.

## In the terminal

`paidfor-cli.exe` prints the same as text. The exit code is 1 when something is slow, so it can check many computers from a script.

## Good to know

- It compares settings and connections. It is not a benchmark, and does not notice a part that is too hot or broken.
- paidfor only reads. *Open the settings* opens the right page of Windows, and you change it yourself.
- The speed on the box of memory is not always known to Windows. For Corsair, G.Skill, Kingston, Crucial and TeamGroup, paidfor also reads it from the part number.
- A graphics card slows its link down while it has nothing to do. So only the number of its lanes is compared.
- Parts that Windows says nothing about are left out, as in most virtual machines.
- The rules are tested with made-up parts, and reading them on a server and on virtual machines. If your receipt is wrong, please [open an issue](https://github.com/z00mggwp/paidfor/issues) with the output of `paidfor-cli --en`.

USB disks are not here because [slowport](https://github.com/z00mggwp/slowport) does them.

## Build it

```
powershell -ExecutionPolicy Bypass -File build.ps1 -Tests
build\tests.exe
```

It uses the compiler that is part of Windows. See [CONTRIBUTING.md](CONTRIBUTING.md). [MIT](LICENSE)
