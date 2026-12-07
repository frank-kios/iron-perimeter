# คู่มือสร้างเกม Iron Perimeter บนคอม Windows ของคุณ (ภาษาไทย)

คู่มือนี้ใช้ **Unity ที่ติดตั้งบนคอมของคุณเอง** สร้างไฟล์ติดตั้งเกม (`.apk`) แล้วลงมือถือ Android
ไม่ต้องใช้ GitHub Actions, ไม่ต้องใส่ license หรือรหัสผ่านที่ไหนเลย
(Unity Personal ใช้ license บน CI ไม่ได้ จึงเปลี่ยนมาสร้างบนเครื่องคุณแทน)

ใช้เวลาครั้งแรกประมาณ 20-40 นาที (ส่วนใหญ่คือรอ Unity import และ build ครั้งแรก) ครั้งต่อไปเร็วขึ้นมาก

---

## สิ่งที่ต้องมี

- Windows PC ที่ติดตั้ง **Unity Hub** และ **Unity 6000.3.30f1** พร้อมโมดูล **Android Build Support**
  (รวม **OpenJDK** และ **Android SDK & NDK Tools** ที่ติ๊กมาพร้อมกัน)
  ตำแหน่งปกติ: `C:\Program Files\Unity\Hub\Editor\6000.3.30f1`
  - ถ้าตอนติดตั้งไม่ได้ติ๊กโมดูลนี้: Unity Hub -> **Installs** -> ไอคอนเฟืองของ 6000.3.30f1 -> **Add modules** -> ติ๊ก **Android Build Support** และสองช่องย่อยข้างใน
- **Git** (https://git-scm.com/download/win)
- มือถือ Android (Android 8.0 ขึ้นไป) และสาย USB

---

## ขั้นตอนที่ 1: ดึงโค้ดลงเครื่อง

เปิด Command Prompt หรือ PowerShell ในโฟลเดอร์ที่ต้องการเก็บโปรเจกต์ แล้วพิมพ์

```
git clone https://github.com/frank-kios/iron-perimeter.git
cd iron-perimeter
```

ครั้งต่อไปที่อยากได้โค้ดล่าสุด ให้เข้าโฟลเดอร์แล้วพิมพ์ `git pull`

> เก็บโปรเจกต์ไว้ในพาธสั้นๆ ที่ไม่มีภาษาไทยหรืออักขระพิเศษ เช่น `C:\dev\iron-perimeter` (พาธยาวหรือมีภาษาไทยทำให้ Android build พังได้)

## ขั้นตอนที่ 2: เปิดโปรเจกต์ใน Unity Hub (ครั้งแรก)

1. เปิด Unity Hub -> **Projects** -> ปุ่ม **Add** -> **Add project from disk** -> เลือกโฟลเดอร์ `iron-perimeter`
2. ตรวจว่าคอลัมน์ Editor Version เป็น **6000.3.30f1** แล้วคลิกชื่อโปรเจกต์เพื่อเปิด
3. สิ่งที่จะเกิดขึ้นในการเปิดครั้งแรก (ปกติทั้งหมด ไม่ต้องตกใจ):
   - Unity ดาวน์โหลดแพ็กเกจ (URP, Test Framework ฯลฯ) ต้องต่ออินเทอร์เน็ต
   - แถบ **Importing / Compiling** นาน 5-15 นาที (สร้างโฟลเดอร์ `Library` ครั้งแรก)
   - ถ้ามีหน้าต่างถาม **Enter Safe Mode?** แปลว่ามี error ในโค้ด ให้กด **Ignore** (ไม่เข้า Safe Mode) แล้วส่ง error มาให้ AI ตามขั้นตอนที่ 6
   - ถ้ามีหน้าต่างถามเรื่อง **Input System / Backend** หรืออัปเกรดแพ็กเกจ ให้กด **No / Cancel** (โปรเจกต์ใช้ Input Manager แบบเดิม)
   - ข้อความ Warning สีเหลืองใน Console เป็นเรื่องปกติ สนใจเฉพาะ **Error สีแดง**
4. เมื่อ import เสร็จ ลองกด **Play** (สามเหลี่ยมด้านบน) ใน scene `Assets/Game/Scenes/Boot` ควรเห็นแผนที่หญ้าและปุ่มป้อม
   (ถ้าไม่เห็นหรือ Console แดง ให้ส่งภาพ/ข้อความ error มาให้ AI)
5. **ปิด Unity Editor** ก่อนไปขั้นตอนที่ 3 (ตัวช่วย build ใช้โปรเจกต์เดียวกัน เปิดซ้อนกันไม่ได้)

> ทางลัด: ถ้าอยากสร้างจากใน Editor เลยโดยไม่ใช้ตัวช่วย: เมนู **Iron Perimeter -> Build Android Debug APK**
> ผลลัพธ์อยู่ที่ `Builds\Android\IronPerimeter-debug.apk` และสรุปผลอยู่ที่ `Builds\logs\last-build-summary.txt`

## ขั้นตอนที่ 3: รันตัวช่วย build (คลิกเดียว)

ดับเบิลคลิกไฟล์ **`tools\build-android.bat`** (หรือพิมพ์ `tools\build-android.bat` ใน Command Prompt)

ตัวช่วยจะหา Unity 6000.3.30f1 เอง แล้วทำตามลำดับ

1. import + compile โปรเจกต์
2. รัน EditMode tests
3. build Android debug APK

ทุกขั้นตอนเขียน log เป็นข้อความธรรมดาที่ `Builds\logs\<วันที-เวลา>\` (เช่น `1-import.log`, `2-editmode-tests.log`, `3-build-android.log`)
และสร้างไฟล์สรุปสั้นๆ ที่ **`Builds\logs\latest-summary.txt`** ตอนจบหน้าต่างจะเปิดโฟลเดอร์ผลลัพธ์ให้เอง

ตัวเลือกเพิ่มเติม (พิมพ์ใน PowerShell): `powershell -ExecutionPolicy Bypass -File tools\build-android.ps1 -SkipTests` (ข้ามเทสต์), `-WithPlayMode` (รัน PlayMode tests ด้วย),
`-UnityExe "D:\path\to\Unity.exe"` (ระบุตำแหน่ง Unity เองถ้าไม่ได้ติดตั้งที่ตำแหน่งปกติ)

ครั้งแรกอาจใช้เวลา 10-25 นาที (Gradle ดาวน์โหลดไลบรารี, IL2CPP คอมไพล์) ระหว่างนั้นหน้าต่างอาจดูนิ่ง ให้รอ

## ขั้นตอนที่ 4: หาไฟล์ APK

ถ้าสำเร็จ ในสรุปจะเขียนว่า `RESULT: SUCCESS` และไฟล์อยู่ที่

```
<โฟลเดอร์โปรเจกต์>\Builds\Android\IronPerimeter-debug.apk
```

## ขั้นตอนที่ 5: ติดตั้งลงมือถือ Android

**แบบ A: คัดลอกไฟล์ (ง่ายสุด)**

1. ต่อมือถือกับคอมด้วยสาย USB เลือกโหมด **File transfer** (ถ่ายโอนไฟล์) แล้วคัดลอก `IronPerimeter-debug.apk` ไปไว้ในโฟลเดอร์ Download ของมือถือ
   (หรือส่งผ่าน Google Drive / LINE Keep ก็ได้)
2. บนมือถือ เปิดแอปไฟล์ -> แตะไฟล์ `.apk` -> ติดตั้ง
3. ถ้าระบบถามให้อนุญาต: เปิด **ติดตั้งแอปจากแหล่งที่ไม่รู้จัก (Install unknown apps)** ให้แอปที่ใช้เปิดไฟล์นั้น
4. ถ้า Google Play Protect เตือน: กด **ติดตั้งต่อไป (Install anyway)** (เป็น debug build ที่เราสร้างเอง)

**แบบ B: ติดตั้งผ่าน USB ด้วย adb (เร็วกว่าเมื่อทดสอบซ้ำหลายรอบ)**

1. บนมือถือ: **Settings -> About phone** แตะ **Build number** 7 ครั้งเพื่อเปิด Developer options -> เปิด **USB debugging** แล้วต่อสาย USB และกดอนุญาตบนหน้าจอมือถือ
2. รันใน Command Prompt (adb มากับ Unity อยู่แล้ว):

```
"C:\Program Files\Unity\Hub\Editor\6000.3.30f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" install -r Builds\Android\IronPerimeter-debug.apk
```

ถ้าขึ้น "App not installed" หรือ signature ไม่ตรง: ลบเวอร์ชันเก่าของเกมออกจากมือถือก่อนแล้วติดตั้งใหม่

---

## วิธีเล่นและสิ่งที่ควรลองเมื่อได้ APK (M1 prototype)

1. แตะปุ่มป้อมด้านล่าง (portrait) หรือด้านขวา (landscape) เช่น Machine Gun / Sniper / Mortar / Wall
2. แตะบนแผนที่เพื่อวางตัวอย่างป้อม หรือแตะค้างแล้วลาก (ตัวอย่างจะอยู่เหนือนิ้วเพื่อไม่ให้นิ้วบัง) เส้นเหลืองคือเส้นทางศัตรูที่จะเกิดขึ้น
3. สีเขียว = วางได้, สีแดง = วางไม่ได้ (ข้อความด้านล่างบอกเหตุผล เช่น ปิดทางศัตรูจนเข้าฐานไม่ได้) แล้วกด Build
4. แตะป้อมที่วางแล้วเพื่อขาย (Sell) หรือสลับเป้าหมาย (First/Strongest) แล้วกด Start wave เมื่อพร้อม (เรียกเวฟก่อนเวลาจะได้ทองโบนัส)
5. ใช้สองนิ้วเพื่อซูม/เลื่อนแผนที่, ปุ่ม 1x/2x/3x เร่งเกม, ปุ่ม Back ของ Android = ยกเลิก/พัก

ช่วยลองแล้วบอก AI: ลื่นไหมบนเครื่องจริง (ตัวเลข FPS มุมซ้ายบนใน debug build), ปุ่มกดง่ายไหม, หมุนจอแล้วเลย์เอาต์ถูกไหม,
ตัวเลขความยากพอดีไหม (ด่านนี้ตั้งให้ชนะได้ด้วยการวางป้อมสมเหตุสมผล)

---

## ขั้นตอนที่ 6: ถ้ามี error ส่งกลับมาให้ AI ได้อย่างไร

1. เปิดไฟล์ **`Builds\logs\latest-summary.txt`** ด้วย Notepad แล้ว **คัดลอกทั้งไฟล์** ส่งมาในแชท (ไฟล์สั้น มีแค่ขั้นตอนที่ล้มเหลวและ error แรกๆ)
2. ถ้า AI ขอ log เต็ม: บีบอัด (zip) โฟลเดอร์ `Builds\logs\<วันที-เวลา>` ล่าสุดแล้วแนบมา
3. ถ้า error เกิดตอนเปิดใน Unity Editor (ไม่ได้รันตัวช่วย): คัดลอกข้อความสีแดงใน Console (คลิกขวา -> Copy) หรือใช้ไฟล์ `%LOCALAPPDATA%\Unity\Editor\Editor.log`
4. ถ้าสร้างจากเมนู **Iron Perimeter -> Build Android Debug APK** แล้วล้มเหลว ให้ส่งข้อความในหน้าต่างที่เด้งขึ้นมา หรือไฟล์ `Builds\logs\last-build-summary.txt`

ไฟล์ log มีชื่อผู้ใช้ Windows ในพาธบางส่วน ถ้าไม่สะดวกให้ลบออกก่อนส่ง ห้ามส่งรหัสผ่านหรือไฟล์ license ทางแชท

## แก้ปัญหาเบื้องต้น

| อาการ | วิธีแก้ |
|---|---|
| ตัวช่วยบอกว่า `Unity 6000.3.30f1 was not found` | ติดตั้งเวอร์ชันนี้ใน Unity Hub (Installs -> Install Editor -> Archive) หรือรัน `tools\build-android.ps1 -UnityExe "ที่อยู่\Unity.exe"` |
| ขั้นตอน import ล้มเหลวทันที / log เขียนว่าโปรเจกต์ถูกเปิดอยู่ ("another Unity instance") | ปิด Unity Editor ที่เปิดโปรเจกต์นี้อยู่ แล้วรันใหม่ |
| error `CS....` ในขั้นตอน import | โค้ดมีปัญหา ส่ง `latest-summary.txt` ให้ AI |
| Build ล้มเหลวเรื่อง Android SDK / NDK / JDK | ยังไม่ได้ติดตั้งโมดูล Android ครบ (ดูหัวข้อ "สิ่งที่ต้องมี") หรือใน Unity: Edit -> Preferences -> External Tools ให้ติ๊ก "installed with Unity" ทั้ง JDK, SDK, NDK, Gradle |
| Gradle ล้มเหลว / ดาวน์โหลดไม่ได้ | ตรวจอินเทอร์เน็ต/ไฟร์วอลล์/VPN แล้วรันใหม่ (ไม่ต้องลบอะไร) |
| พาธโปรเจกต์ยาวหรือมีภาษาไทย แล้ว build พัง | ย้ายโปรเจกต์ไปพาธสั้นๆ ภาษาอังกฤษ เช่น `C:\dev\iron-perimeter` |
| PowerShell ขึ้น "running scripts is disabled" | ใช้ `tools\build-android.bat` (มันใส่ `-ExecutionPolicy Bypass` ให้แล้ว) |
| ติดตั้ง APK ไม่ได้ ("App not installed") | ลบเวอร์ชันเก่าของเกมออกจากมือถือก่อน แล้วติดตั้งใหม่ |
| อยากล้างแล้วเริ่มใหม่ | ปิด Unity แล้วลบโฟลเดอร์ `Library`, `Temp`, `Builds` ในโปรเจกต์ (สร้างใหม่เองได้) |

## สิ่งที่จะต้องทำภายหลัง (ยังไม่ต้องทำตอนนี้)

- สมัคร Google Play Console (ค่าธรรมเนียมครั้งเดียว 25 USD) เมื่อใกล้ปล่อยจริง
- สร้าง keystore สำหรับลงนามแอปเวอร์ชันปล่อยจริง (AI จะเตรียมสคริปต์ให้ คุณเป็นคนเก็บไฟล์สำรอง)

---

## ภาคผนวก (ไม่บังคับ): ให้ GitHub Actions รัน Unity เองด้วย license

> **ข้อควรรู้:** ขั้นตอนนี้ **ไม่จำเป็น** และ **ไม่ได้ผลกับ Unity Personal ส่วนใหญ่** เอกสารของ Unity ระบุว่า manual activation
> (license.unity3d.com/manual) ไม่รองรับ Unity Personal และไฟล์ `Unity_lic.ulf` จะมีเฉพาะเมื่อ Hub/Editor บนเครื่องนั้น activate แล้วเท่านั้น
> ทีมเราลองแล้วไม่สำเร็จ จึงใช้การ build บนเครื่องตัวเองตามด้านบนแทน
> ใช้ภาคผนวกนี้ได้เฉพาะถ้าคุณมี license ที่ออกไฟล์ `.ulf` ได้จริง (เช่น Unity Pro/Plus หรือ Personal ที่หาไฟล์ `.ulf` เจอ)

ตอนนี้ CI ทำงานแบบนี้: งาน `Core tests` (ไม่ใช้ license) รันทุกครั้งและเป็นตัวตรวจหลัก ส่วนงาน Unity (`Unity tests`, `Android debug APK`)
จะ **ถูกข้ามอย่างเรียบร้อย** (ไม่ขึ้นสีแดง) ถ้าไม่มี secret `UNITY_LICENSE` ที่เป็นไฟล์ `.ulf` จริง รวมถึง `UNITY_EMAIL` และ `UNITY_PASSWORD`
หากมี license ที่ใช้ได้ ให้ใส่ secret ทั้งสามตัวตามนี้

### ใส่ค่าลับ (Secrets) ใน GitHub

1. เปิด https://github.com/frank-kios/iron-perimeter -> แท็บ **Settings**
2. ซ้ายมือ: **Secrets and variables** -> **Actions** -> ปุ่ม **New repository secret**
3. สร้าง secret 3 ตัว (ชื่อต้องตรงเป๊ะ ตัวพิมพ์ใหญ่):

| Name | Value |
|---|---|
| `UNITY_LICENSE` | เปิดไฟล์ `.ulf` (เช่น `Unity_lic.ulf`) ด้วย Notepad/TextEdit -> เลือกทั้งหมด (Ctrl+A) -> คัดลอก -> วางทั้งก้อน (รวมบรรทัด `<?xml ...` ทั้งหมด) |
| `UNITY_EMAIL` | อีเมลที่ใช้ล็อกอิน Unity ID |
| `UNITY_PASSWORD` | รหัสผ่านของ Unity ID |

   คำแนะนำเรื่องรหัสผ่าน:
   - GameCI แจ้งว่ารหัสผ่านที่มีอักขระพิเศษ (เช่น `$ & ! "`) อาจทำให้ activate ล้มเหลว
     แนะนำใช้รหัสผ่านที่เป็นตัวอักษรอังกฤษพิมพ์เล็ก/ใหญ่และตัวเลขเท่านั้น (เปลี่ยนที่ https://id.unity.com ได้)
   - ใช้ Unity ID แยกสำหรับโปรเจกต์นี้ถ้าเป็นไปได้ (secret ที่เก็บใน GitHub ไม่แสดงให้ใครเห็น
     แต่ควรแยกบัญชีไว้เพื่อความปลอดภัย)
   - **ห้าม** ส่ง license/รหัสผ่านทางแชท หรือ commit ลงใน repo

จากนั้นเปิดแท็บ **Actions** -> **CI** -> **Run workflow** งาน Unity ครั้งแรกใช้เวลา 20-40 นาที (ดาวน์โหลด Docker image ประมาณ 9 GB)
และ APK จะอยู่ในส่วน **Artifacts** ของ run นั้น (`IronPerimeter-android-debug-apk`) ถ้า secret ไม่ถูกรูปแบบ job `Detect Unity license secret`
จะแจ้งเหตุผลในหน้า run แล้วข้ามงาน Unity โดยไม่ล้มเหลว

หลังคัดลอก `.ulf` แล้วควร Sign out จาก Unity Hub บนเครื่องที่ไม่ได้ใช้งาน เพราะ Personal จำกัดจำนวน seat

| อาการ | วิธีแก้ |
|---|---|
| งาน Unity ถูกข้าม มี notice "Unity jobs skipped" | ปกติเมื่อยังไม่ได้ใส่ secrets หรือ `UNITY_LICENSE` ไม่ใช่ไฟล์ `.ulf` (ดูเหตุผลใน notice) |
| log ว่า "Cannot load ULF license" | ค่า secret ไม่ใช่เนื้อหาไฟล์ `.ulf` (ต้องเป็น XML ขึ้นต้นด้วย `<?xml` มี `<License` และ `Signature`) ไฟล์ `.alf` ใช้ไม่ได้ |
| "no available seats" | ปลด activation เก่าที่ https://id.unity.com แล้ว Sign out จาก Unity Hub ทุกเครื่อง |
| รหัสผ่านมีอักขระพิเศษแล้วไม่ผ่าน | เปลี่ยนเป็นตัวอักษร+ตัวเลขล้วน แล้วอัปเดต secret `UNITY_PASSWORD` |
