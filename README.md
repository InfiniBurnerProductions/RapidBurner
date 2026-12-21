[Errors](Errors.md)
# ⚠️ WARNING: READ BEFORE USE!
**IF THE APPLICATION (RAPIDBURNER) SAYS "DISK 0 - C:" DO NOT CLICK START!  
THIS IS YOUR PERSONAL C: WITH WINDOWS ON IT!  
THIS APP SHOULD NOT DETECT C: BUT IF IT DOES, I REPEAT, DO NOT CLICK START!  
IF THE DISK SELECTED HAS IMPORTANT FILES ON IT DO NOT CLICK START!  
ALL DATA ON THE SELECTED DISK WILL BE GONE!  
YOU HAVE BEEN WARNED.**

<img width="381" height="543" alt="RapidBurner Main Window" src="https://github.com/user-attachments/assets/4fdb62c6-3dd5-4082-b667-e9b1bd681f41"/>


### [GitHub Page](https://infiniburnerproductions.github.io/RapidBurner/)

*Note: The website might not be working yet.*


## How to download:
You can either do it from the GitHub site or the GitHub repository:
* **GitHub site:** Go to [here](https://infiniburnerproductions.github.io/RapidBurner/) then click download.
* **GitHub repository:** Go to [here](https://github.com/InfiniBurnerProductions/RapidBurner) then click **Releases**, then **Assets**, then **publish.zip**.

**How to use:** First, extract `publish.zip` in any folder. Then, run `setup.exe` as admin.
##
## Update plans:
### **First Stable Release (V1):**
* Add: UEFI support
* Add: DD mode
* Add: ISO extraction mode
##
### **V2:**
* Add: Working update detection for the installer
##
### **V3:**
* Add: Automatic disk label creation for `grub.cfg` scripts that use `search --no-floppy --fs-uuid --set=root 1234-ABCD-5678-EFGH` so that GRUB can mount correctly and boot without flashing back to the BIOS/Boot Menu
##
### **V3.5 (Pre-Release):**
* Please report bugs in the "[Issues](https://github.com)" tab.
* Add: (BETA) MBR/Legacy BIOS support (*WARNING: MAY NOT WORK CORRECTLY*)
##
### **V4:**
* Make V3.5 final, or correct V3.5 if any errors or bugs are in it.
##
### **V4.5 (Pre-Release):**
* Add: Helper boot partition when inputted ISO has a file bigger than 4GB and needs to be formatted as NTFS (the helper partition will help booting an NTFS partition on the selected disk)
##
### **V5 (Final Release?):**
* Make V4.5 final, or correct V4.5 if any errors or bugs are in it.
#
