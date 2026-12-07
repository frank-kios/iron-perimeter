# คู่มือตั้งค่า Iron Perimeter (ภาษาไทย)

เอกสารนี้บอกสิ่งที่ **คุณ (เจ้าของโปรเจกต์) ต้องทำเอง** เพียงครั้งเดียว เพื่อให้ GitHub Actions
สร้างไฟล์ติดตั้งเกม (APK) และรันเทสต์ Unity ให้อัตโนมัติ ส่วนที่เหลือ AI ทำให้ทั้งหมด

> สรุปสั้นๆ: เราต้องเอา "ไฟล์ license ของ Unity Personal (ฟรี)" ไปใส่ใน GitHub Secrets
> เพราะ AI บนเครื่องคลาวด์ล็อกอินบัญชี Unity ของคุณเองไม่ได้ (ต้องล็อกอินผ่านเบราว์เซอร์/อาจมี 2FA)

ใช้เวลาประมาณ 20-30 นาที (ไม่รวมเวลา CI รันครั้งแรกซึ่งนาน 20-40 นาที)

---

## สิ่งที่ต้องมี

- คอมพิวเตอร์ 1 เครื่อง (Windows / Mac / Linux ก็ได้) สำหรับ **ขั้นตอนที่ 1-3 เท่านั้น** (ใช้ครั้งเดียว)
- บัญชี Unity ID (สมัครฟรีที่ https://id.unity.com)
- บัญชี GitHub ที่เป็นเจ้าของ repo `frank-kios/iron-perimeter`
- โทรศัพท์ Android สำหรับทดสอบ (Android 8.0 ขึ้นไป)

> เงื่อนไข Unity Personal: ฟรีสำหรับรายได้/เงินทุนไม่เกินเพดานที่ Unity กำหนด (ปัจจุบัน 200,000 USD ต่อปี)
> ตรวจเงื่อนไขล่าสุดที่ https://unity.com/products/unity-personal ก่อนเริ่มเสมอ

---

## ขั้นตอนที่ 1: ติดตั้ง Unity Hub และขอ license ฟรี

1. ดาวน์โหลด **Unity Hub** จาก https://unity.com/download แล้วติดตั้ง
2. เปิด Unity Hub แล้ว **Sign in** ด้วย Unity ID ของคุณ (ถ้ายังไม่มี ให้สมัครในหน้านี้)
3. คลิกไอคอนรูปเฟือง (Settings / Preferences) ที่มุมซ้ายล่างหรือบนของ Hub -> เมนู **Licenses**
4. กดปุ่ม **Add** -> เลือก **Get a free personal license** -> ติ๊กยอมรับเงื่อนไข -> **Done**
   - ต้องกดผ่านขั้นตอนนี้ให้ครบ แม้ใน Hub จะเห็นว่ามี license อยู่แล้ว เพราะไฟล์ license จะถูกสร้างตอนกด Add

## ขั้นตอนที่ 2: หาไฟล์ `Unity_lic.ulf`

ไฟล์อยู่ตามตำแหน่งนี้ (โฟลเดอร์เหล่านี้มักถูกซ่อน ต้องเปิด "แสดงไฟล์ที่ซ่อน"):

| ระบบ | ตำแหน่งไฟล์ |
|---|---|
| Windows | `C:\ProgramData\Unity\Unity_lic.ulf` (พิมพ์ path นี้ใน Explorer ได้เลย) |
| Mac | `/Library/Application Support/Unity/Unity_lic.ulf` |
| Linux | `~/.local/share/unity3d/Unity/Unity_lic.ulf` |

**ถ้าหาไฟล์ไม่เจอ:**

1. ใน Unity Hub ไปที่ **Installs** -> **Install Editor** -> แท็บ **Archive** / "download archive" แล้วติดตั้ง
   Unity เวอร์ชัน **6000.3.30f1** (ไม่ต้องเลือก module เสริมก็ได้ เพื่อประหยัดพื้นที่)
2. เปิดโปรเจกต์ใดก็ได้ด้วย editor นั้นหนึ่งครั้ง (สร้างโปรเจกต์ว่างก็ได้) แล้วกลับไปดูไฟล์อีกครั้ง
3. ยังไม่เจอ: แจ้ง AI/ผู้ประสานงานพร้อมข้อความที่ Hub แสดง (ถ้าหน้าจอ Hub ไม่มีตัวเลือก Personal license
   ให้บอกมา จะหาวิธีอื่นให้)

## ขั้นตอนที่ 3: ใส่ค่าลับ (Secrets) ใน GitHub

1. เปิด https://github.com/frank-kios/iron-perimeter -> แท็บ **Settings**
2. ซ้ายมือ: **Secrets and variables** -> **Actions** -> ปุ่ม **New repository secret**
3. สร้าง secret 3 ตัว (ชื่อต้องตรงเป๊ะ ตัวพิมพ์ใหญ่):

| Name | Value |
|---|---|
| `UNITY_LICENSE` | เปิดไฟล์ `Unity_lic.ulf` ด้วย Notepad/TextEdit -> เลือกทั้งหมด (Ctrl+A) -> คัดลอก -> วางทั้งก้อน (รวมบรรทัด `<?xml ...` ทั้งหมด) |
| `UNITY_EMAIL` | อีเมลที่ใช้ล็อกอิน Unity ID |
| `UNITY_PASSWORD` | รหัสผ่านของ Unity ID |

   คำแนะนำเรื่องรหัสผ่าน:
   - GameCI แจ้งว่ารหัสผ่านที่มีอักขระพิเศษ (เช่น `$ & ! "`) อาจทำให้ activate ล้มเหลว
     แนะนำใช้รหัสผ่านที่เป็นตัวอักษรอังกฤษพิมพ์เล็ก/ใหญ่และตัวเลขเท่านั้น (เปลี่ยนที่ https://id.unity.com ได้)
   - ใช้ Unity ID แยกสำหรับโปรเจกต์นี้ถ้าเป็นไปได้ (secret ที่เก็บใน GitHub ไม่แสดงให้ใครเห็น
     แต่ควรแยกบัญชีไว้เพื่อความปลอดภัย)
   - **ห้าม** ส่ง license/รหัสผ่านทางแชท หรือ commit ลงใน repo

## ขั้นตอนที่ 4: ออกจากระบบ Unity Hub (สำคัญ)

หลังคัดลอกไฟล์ `.ulf` แล้ว ให้ **Sign out จาก Unity Hub บนคอมของคุณ**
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
5. ทดสอบ: เปิดเกมควรเห็นพื้นหญ้า 10x12 ช่อง ลูกบาศก์สีทองหมุน และข้อความ "Iron Perimeter" ด้านบน
   ลองหมุนจอ (portrait/landscape) ตัวเลขขนาดจอควรเปลี่ยน
6. ส่งข้อมูลกลับมา: รุ่นมือถือ, เวอร์ชัน Android, RAM, และภาพหน้าจอ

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
