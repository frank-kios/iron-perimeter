# คู่มือตั้งค่า Iron Perimeter (ภาษาไทย)

เอกสารนี้บอกสิ่งที่ **คุณ (เจ้าของโปรเจกต์) ต้องทำเอง** เพียงครั้งเดียว เพื่อให้ GitHub Actions
สร้างไฟล์ติดตั้งเกม (APK) และรันเทสต์ Unity ให้อัตโนมัติ ส่วนที่เหลือ AI ทำให้ทั้งหมด

> สรุปสั้นๆ: เราต้องเอา "ไฟล์ license ของ Unity Personal (ฟรี)" ไปใส่ใน GitHub Secrets
> เพราะ AI บนเครื่องคลาวด์ล็อกอินบัญชี Unity ของคุณเองไม่ได้ (ต้องล็อกอินผ่านเบราว์เซอร์/อาจมี 2FA)

ใช้เวลาประมาณ 20-30 นาที (ไม่รวมเวลา CI รันครั้งแรกซึ่งนาน 20-40 นาที)

---

## สิ่งที่ต้องมี

- คอมพิวเตอร์ 1 เครื่อง (Windows / Mac / Linux ก็ได้) สำหรับ **ขั้นตอนที่ 1-4 เท่านั้น** (ใช้ครั้งเดียว; ทาง A ใช้แค่เว็บเบราว์เซอร์)
- บัญชี Unity ID (สมัครฟรีที่ https://id.unity.com)
- บัญชี GitHub ที่เป็นเจ้าของ repo `frank-kios/iron-perimeter`
- โทรศัพท์ Android สำหรับทดสอบ (Android 8.0 ขึ้นไป)

> เงื่อนไข Unity Personal: ฟรีสำหรับรายได้/เงินทุนไม่เกินเพดานที่ Unity กำหนด (ปัจจุบัน 200,000 USD ต่อปี)
> ตรวจเงื่อนไขล่าสุดที่ https://unity.com/products/unity-personal ก่อนเริ่มเสมอ

---

## ขั้นตอนที่ 1-2: ขอไฟล์ license (`.ulf`) ของ Unity Personal

มี 2 ทาง เลือกทางเดียวพอ ทั้งสองทางให้ผลเหมือนกันคือ "ข้อความ license ทั้งก้อน" ที่จะเอาไปใส่ในขั้นตอนที่ 3

> **สำคัญ:** ใน Unity Hub รุ่นใหม่ (3.7 ขึ้นไป) พอ Sign in แล้ว Unity Personal จะถูกเปิดใช้งานให้อัตโนมัติ
> จึงอาจ **ไม่มีปุ่ม Add / Get a free personal license ให้กด** และไฟล์ `Unity_lic.ulf` จะ **ยังไม่ถูกสร้าง**
> จนกว่าจะมีการติดตั้งและเปิด Unity Editor จริงบนเครื่องนั้นหนึ่งครั้ง (ทางที่ B ด้านล่างจึงต้องลง Editor)

### ทาง A: ขอไฟล์ผ่าน GitHub Actions (ไม่ต้องติดตั้ง Unity เลย ใช้ประมาณ 10 นาที)

ลองทางนี้ก่อน เพราะไม่ต้องดาวน์โหลดอะไร แต่ **มีความเสี่ยง:** เอกสารของ Unity ระบุว่าการ activate แบบ manual
"ไม่รองรับ Unity Personal" ถ้าหน้าเว็บในข้อ A5 ไม่ให้เลือก Unity Personal หรือไม่ยอมออกไฟล์ `.ulf` ให้ข้ามไปทาง B
(workflow ที่ใช้อยู่ที่ `.github/workflows/request-activation-file.yml`)

1. เปิด https://github.com/frank-kios/iron-perimeter -> แท็บ **Actions**
2. ซ้ายมือเลือก workflow **Request Unity activation file** -> ปุ่ม **Run workflow** (เลือก branch `main`) -> **Run workflow** สีเขียว
   (ครั้งแรกต้องดาวน์โหลด Docker image ประมาณ 5 GB ใช้เวลา 3-10 นาที)
3. เมื่อ run เสร็จ (เครื่องหมายถูกสีเขียว) เปิด run นั้น -> เลื่อนลงไปส่วน **Artifacts** -> ดาวน์โหลด
   `Unity_v6000.3.30f1.alf` (จะได้ไฟล์ zip ให้แตกออกมาเป็นไฟล์ `.alf`)
4. เปิด https://license.unity3d.com/manual แล้วล็อกอินด้วย Unity ID
5. อัปโหลดไฟล์ `.alf` -> เลือก **Unity Personal Edition** (และตอบว่าไม่ได้ใช้เพื่อการค้าเกินเพดาน ตามจริง) -> **Next**
6. กด **Download license file** จะได้ไฟล์นามสกุล `.ulf`
7. ไปขั้นตอนที่ 3 โดยใช้เนื้อหาในไฟล์ `.ulf` นี้เป็นค่า `UNITY_LICENSE`

### ทาง B: ผ่าน Unity Hub + Unity Editor บนคอมของคุณ (ได้ผลแน่นอน แต่ต้องดาวน์โหลดหลาย GB)

1. ดาวน์โหลด **Unity Hub** จาก https://unity.com/download แล้วติดตั้ง
2. เปิด Hub แล้ว **Sign in** ด้วย Unity ID (สมัครฟรีได้ที่ https://id.unity.com)
3. ตรวจ license: คลิกไอคอนโปรไฟล์ (มุมบนขวา) -> **Manage licenses** หรือไอคอนเฟือง **Settings** -> **Licenses**
   - ถ้าเห็น **Unity Personal** อยู่แล้ว แปลว่า Hub เปิดใช้งานให้แล้ว ไม่ต้องกดอะไรเพิ่ม
   - ถ้าไม่เห็น ให้กด **Add license** -> **Get a free personal license** -> ยอมรับเงื่อนไข -> **Done**
4. ติดตั้ง Editor: **Installs** -> **Install Editor** -> แท็บ **Archive** (หรือ "download archive") ->
   เลือกเวอร์ชัน **6000.3.30f1** (ไม่ต้องเลือก module เสริม) -> Install
5. สร้างโปรเจกต์ว่างด้วย editor นั้น (**Projects** -> **New project**) แล้วรอจน Editor เปิดขึ้นมาหนึ่งครั้ง
   ตอนนี้ไฟล์ license จะถูกสร้าง จากนั้นปิด Editor ได้
6. เปิดไฟล์ license ตามตำแหน่งนี้ (โฟลเดอร์มักถูกซ่อน ต้องเปิด "แสดงไฟล์ที่ซ่อน"):

| ระบบ | ตำแหน่งไฟล์ |
|---|---|
| Windows | `C:\ProgramData\Unity\Unity_lic.ulf` (พิมพ์ path นี้ใน Explorer ได้เลย) |
| Mac | `/Library/Application Support/Unity/Unity_lic.ulf` |
| Linux | `~/.local/share/unity3d/Unity/Unity_lic.ulf` |

   ถ้ายังไม่เจอไฟล์: ตรวจว่า Sign in อยู่และ Editor เปิดสำเร็จจริง (ไม่ขึ้นหน้าให้ activate) แล้วลองเปิด Editor อีกครั้ง
   ยังไม่เจออีก: แจ้ง AI/ผู้ประสานงานพร้อมภาพหน้าจอ Hub

## ขั้นตอนที่ 3: ใส่ค่าลับ (Secrets) ใน GitHub

1. เปิด https://github.com/frank-kios/iron-perimeter -> แท็บ **Settings**
2. ซ้ายมือ: **Secrets and variables** -> **Actions** -> ปุ่ม **New repository secret**
3. สร้าง secret 3 ตัว (ชื่อต้องตรงเป๊ะ ตัวพิมพ์ใหญ่):

| Name | Value |
|---|---|
| `UNITY_LICENSE` | เปิดไฟล์ `.ulf` (จากทาง A หรือ `Unity_lic.ulf` จากทาง B) ด้วย Notepad/TextEdit -> เลือกทั้งหมด (Ctrl+A) -> คัดลอก -> วางทั้งก้อน (รวมบรรทัด `<?xml ...` ทั้งหมด) |
| `UNITY_EMAIL` | อีเมลที่ใช้ล็อกอิน Unity ID |
| `UNITY_PASSWORD` | รหัสผ่านของ Unity ID |

   คำแนะนำเรื่องรหัสผ่าน:
   - GameCI แจ้งว่ารหัสผ่านที่มีอักขระพิเศษ (เช่น `$ & ! "`) อาจทำให้ activate ล้มเหลว
     แนะนำใช้รหัสผ่านที่เป็นตัวอักษรอังกฤษพิมพ์เล็ก/ใหญ่และตัวเลขเท่านั้น (เปลี่ยนที่ https://id.unity.com ได้)
   - ใช้ Unity ID แยกสำหรับโปรเจกต์นี้ถ้าเป็นไปได้ (secret ที่เก็บใน GitHub ไม่แสดงให้ใครเห็น
     แต่ควรแยกบัญชีไว้เพื่อความปลอดภัย)
   - **ห้าม** ส่ง license/รหัสผ่านทางแชท หรือ commit ลงใน repo

## ขั้นตอนที่ 4: ออกจากระบบ Unity Hub (สำคัญ)

(เฉพาะทาง B หรือถ้าเคย Sign in Unity Hub ไว้) หลังคัดลอกไฟล์ `.ulf` แล้ว ให้ **Sign out จาก Unity Hub บนคอมของคุณ**
เพราะ Unity Personal ปัจจุบันจำกัดจำนวน seat ต่อองค์กร ถ้า Hub ยังค้าง seat อยู่ CI อาจ activate ไม่ได้
(Hub 3.7+ ไม่มีปุ่ม Return license ของ Personal การ Sign out คือการคืน license)

## ขั้นตอนที่ 5: สั่งให้ CI ทำงาน

1. ไปที่แท็บ **Actions** ของ repo -> เลือก workflow **CI** -> **Run workflow** (เลือก branch ที่ต้องการ)
   หรือ push/เปิด Pull Request ตามปกติ
2. ครั้งแรกใช้เวลา **20-40 นาที** (ต้องดาวน์โหลด Docker image ของ Unity ประมาณ 9 GB) ครั้งต่อไปเร็วขึ้นเพราะมี cache
3. งานใน CI:
   - `Core tests` : รันเสมอ ไม่ต้องใช้ license
   - `Unity tests (editmode / playmode)` : รันเมื่อมี secrets ครบ
   - `Android debug APK` : สร้างไฟล์ติดตั้ง
   - ถ้ายังไม่ใส่ secrets งาน Unity จะถูกข้าม (ขึ้นข้อความ notice) ไม่ถือว่า fail

## ขั้นตอนที่ 6: ดาวน์โหลดและติดตั้ง APK บนมือถือ

1. เปิดหน้า run ที่เสร็จแล้วใน **Actions** -> เลื่อนลงไปส่วน **Artifacts** -> ดาวน์โหลด
   `IronPerimeter-android-debug-apk` (เป็นไฟล์ zip ข้างในมี `.apk`)
2. ส่งไฟล์ `.apk` เข้ามือถือ (สาย USB, Google Drive, LINE Keep ฯลฯ) แล้วแตะเพื่อติดตั้ง
3. ถ้าระบบถามให้อนุญาต: เปิด **ติดตั้งแอปจากแหล่งที่ไม่รู้จัก (Install unknown apps)** ให้แอปที่ใช้เปิดไฟล์นั้น
4. ถ้า Google Play Protect เตือนว่าไม่รู้จักแอป: กด **ติดตั้งต่อไป (Install anyway)** (เป็น debug build ที่เราสร้างเอง)
5. ทดสอบ: เปิดเกมควรเห็นแผนที่หญ้า 10x12 ช่อง แถบทอง/ชีวิตด้านบน และปุ่มสร้างป้อมด้านล่าง
   ลองหมุนจอ (portrait/landscape) แถบปุ่มควรย้ายไปอยู่ด้านขวา
6. ส่งข้อมูลกลับมา: รุ่นมือถือ, เวอร์ชัน Android, RAM, และภาพหน้าจอ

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

## (ทางเลือก) ให้ AI รัน Unity บนเครื่องคลาวด์ได้เองด้วย

ถ้าคุณยอมเก็บไฟล์ `Unity_lic.ulf` เป็น secret ของ Cursor Cloud Agent ได้ AI จะนำไปวางที่
`~/.local/share/unity3d/Unity/Unity_lic.ulf` บนเครื่องคลาวด์ แล้วรัน editor/เทสต์/build เองได้โดยไม่ต้องรอ CI
(ยังไม่ได้ทดสอบจริงเพราะยังไม่มี license) ข้อควรระวัง: license Personal มีจำนวน seat จำกัด
ถ้าใช้ทั้ง CI และเครื่องคลาวด์พร้อมกันอาจชนกัน

---

## แก้ปัญหาเบื้องต้น

| อาการ | วิธีแก้ |
|---|---|
| งาน Unity ถูกข้าม มี notice "Unity jobs skipped" | ยังไม่ได้ใส่ secrets ครบ 3 ตัว หรือพิมพ์ชื่อผิด (ต้องเป็น `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`) |
| CI ขึ้น error "contains the activation REQUEST (.alf)" | คุณวางเนื้อหาไฟล์ `.alf` (ไฟล์คำขอ ขนาดประมาณ 800 ไบต์) ลงใน secret ให้เอาไฟล์ `.alf` ไปอัปโหลดที่ https://license.unity3d.com/manual ก่อน แล้วดาวน์โหลดไฟล์ `.ulf` ที่ได้กลับมา และวางเนื้อหาของไฟล์ `.ulf` นั้นแทน |
| CI ขึ้น error "UNITY_LICENSE is not a Unity license file" หรือ log ว่า "Cannot load ULF license: Data at the root level is invalid" | ค่าใน secret `UNITY_LICENSE` ไม่ใช่เนื้อหาไฟล์ `.ulf` (ไฟล์จริงเป็น XML ยาวประมาณ 2-3 KB ขึ้นต้นด้วย `<?xml` และมีคำว่า `<License`) ให้เปิดไฟล์ `.ulf` ด้วย Notepad -> Ctrl+A -> Ctrl+C แล้ววางทั้งก้อนลงใน secret ใหม่ (ไม่ใช่ชื่อไฟล์ ไม่ใช่ path ไม่ใช่ serial) |
| ขึ้นข้อความทำนอง "No valid Unity Editor license" / activation failed | ตรวจว่าคัดลอกไฟล์ `.ulf` ครบทั้งก้อน, ไม่มีช่องว่าง/ตัวอักษรเกิน, ใช้อีเมล/รหัสผ่านของบัญชีเดียวกับที่ activate |
| ขึ้นทำนอง "no available seats" / seat ถูกใช้อยู่ | เข้า https://id.unity.com -> ส่วน Subscriptions/Licenses/Activations ของบัญชี -> ปลด activation เก่า แล้ว Sign out จาก Unity Hub บนทุกเครื่อง จากนั้น Re-run job |
| รหัสผ่านมีอักขระพิเศษ แล้ว activate ไม่ผ่าน | เปลี่ยนเป็นรหัสผ่านตัวอักษร+ตัวเลขล้วน แล้วอัปเดต secret `UNITY_PASSWORD` |
| เปิด 2FA ไว้ | ปกติ GameCI ใช้ไฟล์ `.ulf` เป็นหลัก ถ้ายังไม่ผ่าน แจ้ง AI พร้อม log เพื่อหาวิธีอื่น |
| Docker image ไม่พบ / error ตอนดึง image | แจ้ง AI พร้อม log; มีแผนสำรองคือเปลี่ยน Unity เป็นเวอร์ชันที่มี image รุ่นเก่า (ดู `docs/PIPELINE.md`) |
| Runner พื้นที่ดิสก์เต็ม | workflow ล้างพื้นที่ให้อยู่แล้ว ถ้ายังเต็มให้แจ้ง AI |
| ติดตั้ง APK ไม่ได้ ("App not installed") | ลบเวอร์ชันเก่าของเกมออกก่อน (คนละ key ลงนามกัน) แล้วติดตั้งใหม่ |
| อยากให้ CI ไม่รันบน Pull Request ทุกครั้ง (กลัวเปลือง) | repo เป็น public จึงรัน Actions ได้ฟรีไม่จำกัดนาที แจ้ง AI ถ้าต้องการลดจำนวนครั้ง |

## สิ่งที่จะต้องทำภายหลัง (ยังไม่ต้องทำตอนนี้)

- สมัคร Google Play Console (ค่าธรรมเนียมครั้งเดียว 25 USD) เมื่อใกล้ปล่อยจริง
- สร้าง keystore สำหรับลงนามแอปเวอร์ชันปล่อยจริง (AI จะเตรียมสคริปต์ให้ คุณเป็นคนเก็บไฟล์สำรอง)
