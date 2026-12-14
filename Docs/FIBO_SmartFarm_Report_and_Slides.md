# เอกสารสรุปการพัฒนาเกม FIBO 5G Smart Farm (ฉบับใช้ทำรายงาน & สไลด์นำเสนอ)

> **โปรเจกต์:** `FRA442_G999` | **Engine:** Unity 6.3 LTS (`6000.3.22f1`) | **Scene หลัก:** `Assets/Project/Scenes/Level_01_Farm.unity`  
> **แนวเกม:** Business Management & Simulation + Block-Based Programming Automation (Endless Single-Level)

---

## สารบัญ
1. [ภาพรวมและแนวคิดของเกม](#1-ภาพรวมและแนวคิดของเกม)
2. [ภาพหน้าจอเกมทั้งหมด (Screenshots Showcase)](#2-ภาพหน้าจอเกมทั้งหมด-screenshots-showcase)
3. [สถาปัตยกรรมระบบและโครงสร้างไฟล์ (System Architecture)](#3-สถาปัตยกรรมระบบและโครงสร้างไฟล์-system-architecture)
4. [ขั้นตอนการสร้างเกมอย่างละเอียด (Development Workflow)](#4-ขั้นตอนการสร้างเกมอย่างละเอียด-development-workflow)
5. [เจาะลึกโค้ดสำคัญและเหตุผลเชิงเทคนิค (Code & Design Rationale)](#5-เจาะลึกโค้ดสำคัญและเหตุผลเชิงเทคนิค-code--design-rationale)
6. [ปัญหาที่พบระหว่างทดสอบและการแก้ไข (Troubleshooting)](#6-ปัญหาที่พบระหว่างทดสอบและการแก้ไข-troubleshooting)
7. [โครงร่างสำหรับนำไปจัดทำสไลด์ (Slide Deck Outline)](#7-โครงร่างสำหรับนำไปจัดทำสไลด์-slide-deck-outline)

---

## 1. ภาพรวมและแนวคิดของเกม

**FIBO 5G Smart Farm** พัฒนาขึ้นจากแนวคิดการผสมผสานเกมบริหารฟาร์ม (*Farm Frenzy 2*) เข้ากับเกมเขียนโค้ดควบคุมเครื่องจักร (*The Farmer Was Replaced*) โดยให้ผู้เล่นรับบทบัณฑิตวิศวกรรมหุ่นยนต์ (FIBO) ที่กลับไปพลิกฟื้นฟาร์มดั้งเดิมของคุณปู่ให้กลายเป็น **สมาร์ตฟาร์ม 5G อัตโนมัติ**

### วงจรการเล่นหลัก (Core Gameplay Loop)
1. **เพาะปลูกแบบไล่ระดับ (3 พืช):** ซื้อเมล็ดพันธุ์ล่วงหน้าและเลือกปลูก **ข้าว (15 วินาที)** → **ข้าวโพด (25 วินาที)** → **ทุเรียน (45 วินาที)**
2. **เลี้ยงสัตว์และห่วงโซ่อาหาร:** นำ **ข้าว** ไปเลี้ยงไก่ในเล้า (`ChickenCoop`) เพื่อเก็บ **ไข่** และปลดล็อค **คอกวัว (`CowBarn`)** เพื่อนำ **ข้าวโพด** ไปเลี้ยงวัวและรีด **นม** *(อาหาร 1 ครั้งอยู่ได้ 90 วินาที = ครึ่งวัน)*
3. **กลไกราคาตลาดรายวัน & บิลสิ้นวัน (180 วินาที/วัน):** ทั้งราคาซื้อเมล็ดและราคาขายผลผลิตเปลี่ยนแปลงทุกวัน เมื่อหมดวันระบบจะสรุปรายรับ-รายจ่าย และหัก **ค่าน้ำ, ค่าไฟ (ตามการใช้งานหุ่นยนต์), และภาษี 10%**
4. **ระบบอัตโนมัติแบบ Lego / KidBright:** ผู้เล่นสามารถซื้อโดรน **FIBO Farm Bot 5G** แล้วลากวางบล็อกโค้ดแบบตัวต่อ (Drag & Drop + C-Block เงื่อนไข `IF ... END IF`) เพื่อสั่งให้หุ่นยนต์ซื้อเมล็ด ปลูก เก็บเกี่ยว ให้อาหารสัตว์ และขายผลผลิตเมื่อราคาตลาดสูงได้เอง

---

## 2. ภาพหน้าจอเกมทั้งหมด (Screenshots Showcase)

### 2.1 หน้าจอเริ่มต้นฟาร์ม (Day 1 Start)
เริ่มต้นด้วยเงิน `$120`, เมล็ดข้าว `3` เมล็ด, แปลงปลูกเปิดให้ใช้ `1/6` แปลง, เล้าไก่ที่กำลังรออาหาร (`HUNGRY!`), และแถบ HUD แสดงเงิน/คลังเมล็ด/คลังผลผลิต/เป้าหมายภารกิจ/ราคาตลาด
![หน้าจอเริ่มต้นฟาร์ม](images/01_fresh_start.png)

### 2.2 หน้าต่างเลือกพืชที่จะปลูก (Plant Crop Popup)
เมื่อคลิกแปลงปลูกที่ว่างอยู่ ระบบจะเปิด Popup ให้เลือกปลูกระหว่าง **ข้าว (15s)**, **ข้าวโพด (25s)**, หรือ **ทุเรียน (45s)** พร้อมแสดงจำนวนเมล็ดที่มีและราคาขายวันนี้
![หน้าต่างเลือกพืชที่จะปลูก](images/02_plant_popup.png)

### 2.3 หน้าต่างร้านค้า (Farm Market Shop — ซื้อเมล็ด, ซื้อวัว, ขายผลผลิต)
แยกหน้าต่างร้านค้าออกจากหน้าอัปเกรดอย่างชัดเจน: ฝั่งซ้ายสำหรับ **ซื้อเมล็ดพันธุ์ 3 ชนิด** (`+1` / `+5` ราคาเปลี่ยนทุกวัน) และ **ซื้อคอกวัวนม (`$180`)**, ฝั่งขวาสำหรับ **ขายผลผลิตทั้ง 5 ชนิด**
![หน้าต่างร้านค้า](images/03_shop_market.png)

### 2.4 หน้าต่างอัปเกรดฟาร์ม (FIBO 5G Farm Upgrades & Tech)
หน้าต่างสำหรับอัปเกรดโครงสร้างพื้นฐานระยะยาว 6 สาย ได้แก่ ขยายแปลงปลูก (1–6), ระบบน้ำ 5G (เร่งโต/เพิ่มผลผลิต), อัปเกรดเล้าไก่, อัปเกรดคอกวัว, ปลดล็อคโดรน FIBO 5G, และ Bot 5G Overclock
![หน้าต่างอัปเกรดฟาร์ม](images/04_upgrades.png)

### 2.5 ฟาร์มที่อัปเกรดแล้ว (พืช 3 ชนิด + คอกวัว + เล้าไก่ + โดรน FIBO 5G)
แสดงต้นข้าว ข้าวโพด และต้นทุเรียนสุกพร้อมเก็บเกี่ยว, คอกวัวที่มีวัวเดินเคลื่อนไหวพร้อมปุ่มแยก `[Feed]` / `[Collect]` และตัวนับเวลาอาหาร (`Fed: 89s`), เล้าไก่, และโดรนบนแท่นชาร์จ `FIBO 5G DOCK`
![ภาพรวมฟาร์มที่มีพืช 3 ชนิด คอกวัว และโดรน](images/05_farm_3crops_animals_bot.png)

### 2.6 หน้าต่างเขียนโค้ดแบบตัวต่อ Lego / KidBright (Block Coding Workspace)
ระบบลากวางบล็อกตัวต่อ (Drag & Drop) ที่มีหัวต่อ/ร่องหยักคล้าย Lego/KidBright, บล็อกเงื่อนไขทรง **C-Block** (`IF ... END IF`) ที่มีแกนเชื่อมด้านซ้าย, ปุ่ม `[Item]` / `[Value]` ที่กดสลับค่าได้ทันที, ถังขยะลากทิ้ง และไฮไลต์บรรทัดสีเขียว (`>>02`) ขณะหุ่นยนต์ทำงานจริง
![หน้าต่างต่อบล็อกโค้ด Lego/KidBright](images/06_lego_block_coding.png)

### 2.7 หน้าต่างสรุปผลรายวัน (Daily Summary)
เมื่อครบ `180 วินาที` (หรือกด `End Day`) เกมจะหยุดเวลาเพื่อสรุปยอดขาย, ค่าเมล็ด, ค่าอัปเกรด, ค่าน้ำ, ค่าไฟ (รวมจำนวนงานของบอท), ภาษี 10%, กำไรจากการดำเนินงาน, และยอดเงินคงเหลือ (หากเงินติดลบจะเข้าสู่สถานะ `BANKRUPT`)
![หน้าต่างสรุปผลรายวัน](images/07_daily_summary.png)

### 2.8 หน้าเมนูเกมและระบบเซฟ (Game Menu & Save/Load)
เปิดได้จากปุ่ม `Menu` หรือปุ่ม `Esc` แสดงเนื้อเรื่อง/คู่มือเล่นย่อ, สถานะไฟล์เซฟล่าสุด, และปุ่ม `Resume`, `Save Farm Now`, `Load Saved Farm`, `New Farm (Reset)`
![หน้าเมนูเกม](images/08_game_menu.png)

### 2.9 หน้าฉลองความสำเร็จ 5G Farm Tycoon & โหมดเล่นต่อเนื่อง (Endless Mode)
เมื่อทำภารกิจครบ 5 ขั้นจนมีเงินถึง `$1,200` เกมจะแสดงหน้าแสดงความยินดี พร้อมปุ่ม `Keep Farming (Endless)` ให้พัฒนาโค้ดและขยายฟาร์มต่อได้ไม่จำกัดวัน
![หน้าต่าง Tycoon Victory](images/09_tycoon_victory.png)

---

## 3. สถาปัตยกรรมระบบและโครงสร้างไฟล์ (System Architecture)

```mermaid
flowchart TD
    subgraph CoreManagers["Core Managers (FarmManager GameObject)"]
        DC["DayCycleManager (180s/วัน)"]
        MM["MarketManager (สุ่มราคาเมล็ด+ผลผลิตรายวัน)"]
        FM["FarmManager (เงิน, เมล็ด, สต็อก, บัญชี/บิล)"]
        SM["ShopManager (เลเวลอัปเกรด & ปลดล็อค)"]
        MS["MissionManager (ภารกิจ 5 ขั้น)"]
        SV["SaveManager (JSON Save/Load)"]
    end

    subgraph WorldObjects["World Entities"]
        FP["FarmPlot 1..6 (Rice / Corn / Durian)"]
        CC["ChickenCoop + WorldActionButton"]
        CB["CowBarn + PastureCowRoamer + WorldActionButton"]
        BOT["FarmBotController (FiboFarmBot)"]
    end

    subgraph UI["UI Layer (FarmHUD_Canvas - uGUI + TMP)"]
        HUD["FarmHUD (TopBar & DayInfoBar)"]
        PP["PlantPopupUI"]
        SH["ShopUI (ซื้อเมล็ด/วัว/ขายของ)"]
        UP["UpgradesUI (อัปเกรด 6 สาย)"]
        BC["BlockCodingUI + DraggableLegoBlock"]
        DS["DailySummaryUI"]
        GM["GameMenuUI (Menu & Victory)"]
    end

    DC -->|OnDayStarted| MM
    DC -->|OnDayEnded| DS
    MM -->|SetAllMarketPrices| FM
    FM -->|OnDataChanged| HUD
    FM -->|OnDataChanged| MS
    SM -->|ApplyStateToWorld| FP
    SM -->|ApplyStateToWorld| CC
    SM -->|ApplyStateToWorld| CB
    BC -->|Edit/Run Program| BOT
    BOT -->|Plant/Harvest/Feed/Collect/Sell| FP
    BOT -->|Feed/Collect| CC
    BOT -->|Feed/Collect| CB
    BOT -->|Buy/Sell| FM
```

### รายชื่อสคริปต์ทั้งหมดใน `Assets/Project/Scripts/` (20 ไฟล์)

| กลุ่มระบบ | ไฟล์สคริปต์ | หน้าที่หลัก |
|---|---|---|
| **Core & Economy** | `DayCycleManager.cs` | คุมเวลาในเกม `180 วินาที/วัน` (`06:00–22:00`), หยุดเวลาเมื่อจบวัน |
| | `MarketManager.cs` | สุ่มปรับราคาเมล็ด 3 ชนิดและผลผลิต 5 ชนิดทุกวัน พร้อมสัญลักษณ์ `(+)` / `(-)` |
| | `FarmManager.cs` | ศูนย์กลางเงิน, คลังเมล็ด, คลังผลผลิต, บันทึกสถิติรายวัน, คำนวณค่าน้ำ/ค่าไฟ/ภาษี |
| **Farm & Animals** | `FarmPlot.cs` | แปลงปลูกพืช 3 ชนิด (`Empty` → `Growing` → `Ready`) ปรับเวลาโตและผลผลิตตามอัปเกรด |
| | `ChickenCoop.cs` | เล้าไก่ กินข้าว 1 ชิ้นอยู่ได้ `90 วินาที` ผลิตไข่ รองรับการเพิ่มไก่ตามเลเวล |
| | `CowBarn.cs` | คอกวัว (ปลดล็อคจาก Shop) กินข้าวโพด 1 ชิ้นอยู่ได้ `90 วินาที` ผลิตนม พร้อม `PastureCowRoamer` |
| | `WorldActionButton.cs` | ปุ่ม 2D บนโลกเกม (`IPointerClickHandler`) แยกปุ่ม `[Feed]` และ `[Collect]` บนเล้า/คอก |
| **Shop & Upgrades** | `ShopManager.cs` | เก็บสถานะปลดล็อคและเลเวลอัปเกรดทั้งหมด คำนวณสูตรความเร็ว/ผลผลิต/ราคาอัปเกรด |
| | `ShopUI.cs` | หน้าต่างซื้อเมล็ดพันธุ์, ซื้อวัว, และขายผลผลิต 5 ชนิด |
| | `UpgradesUI.cs` | หน้าต่างอัปเกรดฟาร์ม 6 สายแยกจาก Shop |
| | `PlantPopupUI.cs` | หน้าต่างเลือกชนิดพืชเมื่อผู้เล่นคลิกแปลงว่าง |
| **Automation (Lego)** | `BlockCodeSystem.cs` | นิยามโครงสร้างคำสั่ง (`BlockType`, `CodeBlockInstruction`, `BlockCodeHelper`) |
| | `DraggableLegoBlock.cs` | จัดการ Event ลาก-วาง (`IBeginDragHandler`, `IDragHandler`, `IEndDragHandler`, `IPointerClickHandler`) |
| | `BlockCodingUI.cs` | หน้าต่าง Workspace, ถาดบล็อก, เส้น Snap Indicator, ถังขยะ, C-Block Spine, ไฮไลต์บรรทัดที่รัน |
| | `FarmBotController.cs` | Interpreter รันคำสั่งทีละบล็อก (Bounded Evaluation) และ State Machine บังคับโดรนบินทำงาน |
| **Progression & UI** | `FarmHUD.cs` | แถบ TopBar และ DayInfoBar แสดงเงิน, เมล็ด, สต็อก, เวลา, ราคาตลาด, และปุ่มเปิดเมนูต่างๆ |
| | `DailySummaryUI.cs` | หน้าสรุปบัญชีรายวันและปุ่มเริ่มวันถัดไป / Restart เมื่อล้มละลาย |
| | `MissionManager.cs` | ระบบภารกิจ 5 ขั้นพร้อมเงินรางวัลโบนัส |
| | `SaveManager.cs` | บันทึก/โหลดไฟล์ JSON (`fibo_farm_save_v2.json`) และ Auto-Save ทุกเช้าวันใหม่ |
| | `GameMenuUI.cs` | เมนู Pause (`Esc` / ปุ่ม `Menu`) และหน้า Victory (`Keep Farming (Endless)`) |

---

## 4. ขั้นตอนการสร้างเกมอย่างละเอียด (Development Workflow)

ในการพัฒนาได้แบ่งงานออกเป็นขั้นตอนเป็นระบบ เพื่อให้ทดสอบและตรวจสอบคุณภาพได้ทีละส่วน:

1. **เตรียมโครงสร้างและสำรวจ Assets ที่มีในโปรเจกต์**
   - ตรวจสอบแพ็กเกจใน `Packages/manifest.json` (ใช้ URP 2D, uGUI + TextMeshPro, Input System และ `com.unity.pipeline`)
   - สำรวจและนำสไปรต์จาก `Assets/HappyHarvest/` มาใช้ในส่วนที่มีอยู่แล้ว (ต้นข้าว `Sprite_Wheat_*`, ต้นข้าวโพด `Sprite_Corn_*`, แอนิเมชันไก่ และ `Prefab_Cow.prefab`)
   - สร้างสไปรต์ 2D เพิ่มเติมด้วยโค้ด C# (`Assets/Project/Art/`):
     - `Sprite_Durian_01..03.png` (ต้นกล้า → ต้นโตมีผลเขียว → ต้นทุเรียนสุกหนามเหลือง)
     - `Sprite_LegoBlock.png` (ตัวต่อ 9-slice ที่มีหัวต่อด้านบนและร่องเว้าด้านล่าง)

2. **เฟส 1: ระบบเวลา ตลาดรายวัน และบัญชีสิ้นวัน**
   - สร้าง `DayCycleManager` (`180 วินาที/วัน`) และ `MarketManager` (สุ่มราคาทุกเช้าวันใหม่)
   - ปรับ `FarmManager` ให้รองรับการบันทึกยอดขาย/ปลูกระหว่างวัน และคำนวณบิลค่าน้ำ ค่าไฟ ภาษี 10% พร้อมสร้าง `DailySummaryUI`

3. **เฟส 2: แยกหน้าต่างร้านค้า อัปเกรด ขยายแปลง 6 ช่อง และระบบสัตว์เลี้ยง**
   - จัดวาง `FarmPlot_1..6` พอดีกับกรอบดินในฉาก พร้อม `PlantPopupUI` สำหรับเลือกปลูก 3 ชนิด
   - แยก UI เป็น `ShopUI` (ซื้อเมล็ด, ซื้อวัว, ขายผลผลิต) และ `UpgradesUI` (อัปเกรด 6 สาย)
   - เพิ่มระบบให้อาหารไก่/วัวอยู่ได้ 90 วินาที สร้าง `CowBarn` และแยกปุ่มกด `[Feed]` กับ `[Collect]` ด้วย `WorldActionButton`

4. **เฟส 3: ระบบเขียนโค้ดแบบตัวต่อ Lego / KidBright และโดรน FIBO 5G**
   - สร้าง `FiboBotDock` และ `FiboFarmBot` (โดรน 4 ใบพัดหมุนได้) บนฉาก
   - สร้าง `BlockCodeSystem` รองรับบล็อก 20 ชนิด (ซื้อเมล็ด, ปลูก, เก็บเกี่ยว, ให้อาหาร, เก็บไข่/นม, ขาย, รอ, เงื่อนไข `IF ... END IF`)
   - พัฒนา `BlockCodingUI` + `DraggableLegoBlock` ให้ลากบล็อกจากถาดมาต่อบน Workspace, ลากจัดเรียง, ลากลงถังขยะ, และกดเปลี่ยนค่าใน Pill ได้

5. **เฟส 4: ระบบภารกิจ Save/Load และเมนูเกม**
   - เพิ่ม `MissionManager` (5 ขั้นสู่เสี่ยฟาร์ม 5G `$1,200`), `SaveManager` (JSON Auto-save + Manual Save/Load), และ `GameMenuUI` (Pause + Endless Victory)

6. **เฟส 5: ทดสอบ Play Mode และตรวจสอบภาพหน้าจอ**
   - รันทดสอบใน Play Mode จริงทุก Flow ตั้งแต่ Day 1 → สุ่มตลาด → ปลูกพืช 3 ชนิด → ให้อาหารสัตว์ → ลากวางบล็อก Lego → รันโดรนทำงานอัตโนมัติ → Save/Load → จบวัน → Victory พร้อมแก้ Error จนเหลือ `0 Console Errors`

---

## 5. เจาะลึกโค้ดสำคัญและเหตุผลเชิงเทคนิค (Code & Design Rationale)

### 5.1 การสื่อสารแบบ Event-Driven + Singleton
**เลือกใช้อะไร:** ใช้ Singleton (`Instance`) ร่วมกับ C# Event (`event Action OnDataChanged`, `OnDayStarted`, `OnDayEnded`, `OnShopStateChanged`) ในทุก Manager  
**ทำไมถึงเลือกวิธีนี้:**
- แยก **Logic/Data** (`FarmManager`, `DayCycleManager`) ออกจาก **UI** (`FarmHUD`, `ShopUI`, `UpgradesUI`) โดยสิ้นเชิง
- UI ไม่ต้องเช็กค่าใหม่ใน `Update()` ทุกเฟรม (ประหยัด CPU และไม่เกิดขยะหน่วยความจำ) แต่จะ Subscribe เพื่อรีเฟรชตัวเองเฉพาะตอนที่เงิน สต็อก หรือราคาตลาดเปลี่ยนจริง

```csharp
// ตัวอย่างจาก FarmManager.cs
public event Action OnDataChanged;

public bool TryBuySeed(CropType type, int amount = 1)
{
    if (amount <= 0) return false;
    int totalCost = GetSeedCost(type) * amount;
    if (money < totalCost) return false;

    money -= totalCost;
    DailySeedExpense += totalCost;
    AddSeedsInternal(type, amount);
    NotifyUI(); // แจ้งเตือน FarmHUD, ShopUI, ChickenCoop, CowBarn, MissionManager พร้อมกัน
    return true;
}
```

---

### 5.2 การสุ่มราคาตลาดไม่ให้ซ้ำวันเดิม (`MarketManager.cs`)
**เลือกใช้อะไร:** ฟังก์ชัน `RollDifferentPrice` ที่สุ่มราคาในช่วง `[min, max]` แล้วเลื่อน 1 หน่วยหากได้ค่าเดิม  
**ทำไมถึงเลือกวิธีนี้:** ถ้าใช้ `Random.Range` ธรรมดา มีโอกาสที่ราคาจะสุ่มได้ตัวเลขเดิมกับเมื่อวานจนผู้เล่นรู้สึกว่าราคาไม่เปลี่ยน การบังคับให้เปลี่ยนทุกวันทำให้สัญลักษณ์แนวโน้ม `(+)` / `(-)` มีความหมายตลอด และกระตุ้นให้ผู้เล่นตั้งเงื่อนไขบล็อก `IF Price >= $N` เพื่อรอขายวันราคาสูง

```csharp
// จาก MarketManager.cs
private static int RollDifferentPrice(int previous, int minInclusive, int maxInclusive)
{
    int low = Mathf.Min(minInclusive, maxInclusive);
    int high = Mathf.Max(minInclusive, maxInclusive);
    if (low == high) return low;

    int next = UnityEngine.Random.Range(low, high + 1);
    if (next == previous)
    {
        next = previous < high ? previous + 1 : previous - 1;
    }
    return next;
}
```

---

### 5.3 ระบบแปลงปลูกเดียวรองรับพืช 3 ชนิดแบบ Data-Driven (`FarmPlot.cs`)
**เลือกใช้อะไร:** ใช้ `enum CropType { Rice, Corn, Durian }` แทนการสร้างคลาสแยก 3 สคริปต์ (`RicePlot`, `CornPlot`, `DurianPlot`)  
**ทำไมถึงเลือกวิธีนี้:** ผู้เล่นสามารถสลับปลูกพืชชนิดใดก็ได้บนแปลงทั้ง 6 แปลงโดยไม่ซ้ำซ้อนโค้ด และคำนวณเวลาโต/ผลผลิตผ่านตัวคูณอัปเกรด (`EffectiveGrowDuration`, `EffectiveHarvestYield`) ได้จากจุดเดียว รวมถึงปรับจำนวนต้นบนแปลงอัตโนมัติ (ข้าว/ข้าวโพดแสดง 3 กอ ส่วนต้นทุเรียนที่มีทรงพุ่มกว้างแสดง 2 ต้นใหญ่)

---

### 5.4 ระบบให้อาหารสัตว์แบบ Timer 90 วินาทีและปุ่มแยกในโลก 2D (`ChickenCoop.cs`, `CowBarn.cs`, `WorldActionButton.cs`)
**เลือกใช้อะไร:** ใช้ `WorldActionButton` แยก BoxCollider2D ออกเป็น 2 ปุ่ม (`[Feed]` และ `[Collect]`) ทำงานร่วมกับ `Physics2DRaycaster` บน Main Camera  
**ทำไมถึงเลือกวิธีนี้:** เดิมทั้งเล้ามี Collider เดียว ทำให้คลิกตรงไหนก็เก็บไข่อย่างเดียว เมื่อเพิ่มระบบให้อาหารสัตว์จึงแยกปุ่มกดให้ชัดเจนและเปลี่ยนสี/ข้อความตามสถานะจริง (เช่น สีเขียวเมื่อมีอาหารพร้อมให้, สีแดงเข้มเมื่อขาดข้าว/ข้าวโพด) ส่วนตัวนับ `feedRemainingSeconds = 90f` จะหยุดเดินเมื่อเกม Pause (`Time.timeScale = 0` ตอนสรุปผลรายวันหรือเปิดเมนู) โดยอัตโนมัติเพราะคูณ `Time.deltaTime`

---

### 5.5 สถาปัตยกรรมบล็อกโค้ดแบบ Lego / KidBright (Drag & Drop + C-Block + Bounded Interpreter)
ประกอบด้วย 3 ส่วนสำคัญ:

1. **ตัวต่อ 9-Slice + การจัด C-Block (`Sprite_LegoBlock.png` + `BlockCodingUI.cs`):**
   - **ทำไมต้องทำ Sprite แบบ 9-Slice ที่ตั้ง Border ด้านซ้ายกว้างกว่าหัวต่อ (`left=54`):** เพื่อให้เวลาบล็อกยืดขยายตามความยาวหน้าจอหรือข้อความ หัวต่อ Lego ด้านบนและร่องเว้าด้านล่างไม่ยืดเบี้ยวผิดสัดส่วน และใช้ `VerticalLayoutGroup` ที่มีค่า `spacing = -7f` เพื่อให้หัวต่อด้านบนของบล็อกล่างเสียบเข้ากับร่องเว้าของบล็อกบนพอดี
   - **ทำไมต้องสร้าง C-Spine และคู่ `IF ... END IF` อัตโนมัติ:** เวลาลากบล็อก `IF` มาวาง ระบบจะสร้าง `END IF` ปิดคู่ให้อัตโนมัติ (`InsertNewBlockFromPalette`) พร้อมคำนวณระดับการเยื้อง (`ComputeIndentLevels`) และวาดแถบแนวตั้งสีฟ้าด้านซ้าย (`CSpine_d`) เพื่อให้ดูเหมือน C-Block ของ KidBright/Scratch ที่โอบล้อมคำสั่งด้านใน

2. **ระบบลากวางบน uGUI (`DraggableLegoBlock.cs` + `BlockCodingUI.cs`):**
   - ใช้ Interface มาตรฐานของ Unity EventSystem (`IBeginDragHandler`, `IDragHandler`, `IEndDragHandler`) ร่วมกับ `RectTransformUtility.RectangleContainsScreenPoint` เพื่อตรวจจับว่าผู้ใช้ปล่อยบล็อกเหนือพื้นที่ `ProgramViewport` (Workspace) หรือ `TrashDropZone` (ถังขยะ) และคำนวณตำแหน่งเส้น Snap (`CalculateDropInsertIndex`) ระหว่างแถว
   - **ทำไมถึงใช้เทคนิค Hash Check (`ComputeProgramStructureHash`) ก่อน Rebuild แถว:** หากรีสร้าง GameObject ทุกแถวใน Workspace ทุกครั้งที่หุ่นยนต์ขยับบรรทัด UI จะกระพริบและคลิกไม่ติด จึงแยกการสร้างแถวใหม่ (ทำเฉพาะตอนโครงสร้าง/ค่าเปลี่ยน) ออกจากการเปลี่ยนสีไฮไลต์บรรทัดที่กำลังรัน (`UpdateActiveRowHighlight`) ทำให้ลื่นและไม่รบกวนผู้ใช้

3. **ตัวรันโค้ดแบบ Bounded Execution + State Machine (`FarmBotController.cs`):**
   - **ทำไมไม่ใช้ `while(true)` ตรงๆ:** การรันลูปไม่รู้จบใน Unity Main Thread จะทำให้เกมค้าง (Freeze) ทันที จึงออกแบบตัวรันเป็น **State Machine (`Evaluating` → `MovingToTarget` → `Waiting`)** และจำกัดการประเมินบล็อกเงื่อนไขสูงสุด 16 ขั้นต่อเฟรม (`EvaluateStepsBounded`) รวมถึงหน่วงเวลา `0.4s` หากวนครบ 1 รอบแล้วไม่มีเงื่อนไขใดเข้าข่ายเลย เพื่อป้องกันการกิน CPU เปล่าๆ

```csharp
// จาก FarmBotController.cs: เมื่อเงื่อนไข IF เป็นเท็จ จะกระโดดข้ามไปยัง END IF ที่คู่กัน
private void JumpPastMatchingEndIf(int ifIndex)
{
    int depth = 1;
    for (int i = ifIndex + 1; i < program.Count; i++)
    {
        if (BlockCodeHelper.IsCondition(program[i].blockType)) depth++;
        else if (program[i].blockType == BlockType.EndIf)
        {
            depth--;
            if (depth == 0)
            {
                CurrentBlockIndex = i;
                AdvanceToNextBlock();
                return;
            }
        }
    }
    CurrentBlockIndex = ifIndex + 1;
    AdvanceToNextBlock();
}
```

---

### 5.6 ระบบบันทึกข้อมูลแบบ JSON (`SaveManager.cs`)
**เลือกใช้อะไร:** ใช้ `JsonUtility` บันทึก `FarmSaveData` (Plain C# Class ที่ติด `[Serializable]`) ลง `Application.persistentDataPath`  
**ทำไมถึงเลือกวิธีนี้:** `PlayerPrefs` เก็บได้แค่ค่าพื้นฐานทีละคีย์ ไม่เหมาะกับการเก็บ `List<CodeBlockInstruction>` (ชุดบล็อกโค้ดที่ผู้เล่นต่อไว้แบบไดนามิก) การ Serialize เป็นไฟล์ JSON ไฟล์เดียวทำให้เก็บได้ครบทั้งวัน เงิน เมล็ด สต็อก ราคาตลาด เลเวลอัปเกรด สถานะหิวของสัตว์ ภารกิจ และลำดับบล็อกโค้ดทั้งหมดในครั้งเดียว

---

## 6. ปัญหาที่พบระหว่างทดสอบและการแก้ไข (Troubleshooting)

| ปัญหาที่พบในการทดสอบจริง (Play Mode) | สาเหตุ | แนวทางแก้ไขที่ทำแล้ว |
|---|---|---|
| มี UI แปลกปลอม (`9999`, ช่อง Hotbar ว่าง) โผล่ทับหน้าจอและเกิด `NullReferenceException` | เมื่อนำ `Prefab_Cow.prefab` และ `Chicken` จากแพ็ก `HappyHarvest` มาใช้ สคริปต์ `BasicAnimalMovement` และ `ShadowInstance` ของแพ็กเดิมไปเรียก `HappyHarvest.GameManager.Instance` ซึ่งโหลดเทมเพลต UI ของแพ็กขึ้นมาอัตโนมัติ | ถอดสคริปต์ของ `HappyHarvest.*` ออกจากแม่ไก่และ `CowTemplate` แล้วสร้างสคริปต์ `PastureCowRoamer` ควบคุมแอนิเมชันการเดินของวัวในรั้วคอกเอง ผลลัพธ์: **0 Console Errors** และ **0 Stray UI** |
| ตัวโดรน `FiboFarmBot` บินซ้อนด้านหลังแม่ไก่เมื่อลงไปเก็บไข่ | `Chicken_1..3` อยู่ใน Sorting Layer `"Objects"` ส่วนโดรนถูกสร้างใน `"Default"` | เพิ่ม `SortingGroup` ให้ `VisualRoot` ของโดรนและตั้งเป็น `"Objects"` Order `50` เพื่อให้บินอยู่เหนือสัตว์และแปลงปลูกเสมอ |
| แปลงปลูกเดิมในฉากมีรูปต้นข้าวถูก Scale ยืดเกินขอบแปลง | `Transform.localScale` ของ `FarmPlot_1` เดิมถูกขยายเป็น `(22, 12, 1)` | แยกโครงสร้างเป็น `BedBorder`, `BedBackground` และ `Crop_0..2` ที่กำหนด Scale แยกจาก Collider เพื่อให้ต้นข้าว ข้าวโพด และต้นทุเรียนแสดงขนาดสมส่วนพอดีกรอบ |

---

## 7. โครงร่างสำหรับนำไปจัดทำสไลด์ (Slide Deck Outline)

สามารถนำหัวข้อและภาพด้านล่างไปวางใน Canva เพื่อนำเสนอโปรเจกต์ได้ทันที:

- **สไลด์ 1 — Title:** ชื่อเกม **FIBO 5G Smart Farm** | *Business Simulation + Block-Based Automation*
- **สไลด์ 2 — Problem & Story:** บัณฑิต FIBO กลับบ้านพัฒนาฟาร์มดั้งเดิมสู่ฟาร์ม 5G ด้วยทุนจำกัด → ต้องบริหารเงินและเขียนโค้ดคุมเครื่องจักรเอง
- **สไลด์ 3 — Core Gameplay & Farm Expansion:** ใช้ภาพ `01_fresh_start.png` และ `05_farm_3crops_animals_bot.png` อธิบายพืช 3 ชนิด (ข้าว 15s / ข้าวโพด 25s / ทุเรียน 45s) + การเลี้ยงไก่และวัว (ให้อาหารอยู่ได้ครึ่งวัน 90s)
- **สไลด์ 4 — Economic System (Shop vs Upgrades & Daily Market):** ใช้ภาพ `02_plant_popup.png`, `03_shop_market.png`, `04_upgrades.png`, `07_daily_summary.png` อธิบายการแยก Shop/Upgrades, ราคาตลาดผันผวนทุกวัน, และบิลค่าน้ำ-ค่าไฟ-ภาษี
- **สไลด์ 5 — Block-Based Automation (Lego / KidBright Style):** ใช้ภาพ `06_lego_block_coding.png` อธิบายการลากวางบล็อก C-Block `IF ... END IF` และวิธีที่โดรนตัดสินใจทำงานจริง
- **สไลด์ 6 — Software Architecture & Technical Highlights:** ใช้ Mermaid Diagram ในหัวข้อที่ 3 + อธิบาย 3 จุดเด่นด้านโค้ด (Event-Driven, State Machine Interpreter, JSON Save System)
- **สไลด์ 7 — Testing, Debugging & Result:** ตารางปัญหาที่แก้จริง (`BasicAnimalMovement` stray UI, Sorting Layer, Bounded Eval) + ภาพ `09_tycoon_victory.png` (ผลทดสอบ 0 Errors)
