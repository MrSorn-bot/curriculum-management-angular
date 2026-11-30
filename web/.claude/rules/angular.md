---
paths:
  - "src/**"
---

# Angular 21 Guidelines

> API ของ Angular เปลี่ยนเร็ว: ก่อนใช้ API ที่ไม่แน่ใจ ให้เช็กเอกสาร v21 (Context7 / angular.dev) หรือ type ใน `node_modules/@angular/*` ก่อน ห้ามใช้ pattern เก่าจาก training data

## Components

- ใช้ standalone เสมอ (ค่า default ไม่ต้องเขียน `standalone: true`) ห้ามสร้าง `NgModule`
- ตั้ง `changeDetection: ChangeDetectionStrategy.OnPush`
- ใช้ `input()`, `output()`, `model()` แทน `@Input()`/`@Output()`
- ใช้ `inject()` แทน constructor injection
- แยก template/style ออกเป็นไฟล์ (`templateUrl`, `styleUrl`) ตามแบบ `app.ts` ยกเว้น component ที่เล็กมาก
- Component 1 ตัวทำหน้าที่เดียว ถ้า template ยาวเกิน ~150 บรรทัดให้พิจารณาแยก

## State และ Reactivity

- แอปเป็น **zoneless** ดังนั้น state ที่แสดงบนหน้าจอต้องเป็น `signal()`/`computed()` ไม่งั้นหน้าจอจะไม่อัปเดต
- ค่าที่คำนวณจาก state อื่นให้ใช้ `computed()` ไม่ต้องเก็บซ้ำ
- `effect()` ใช้กับ side effect เท่านั้น (log, sync ไป storage) ห้ามใช้ set signal อื่นต่อกันเป็นทอดๆ
- ข้อมูลจาก HTTP: ใช้ `resource()`/`httpResource()` หรือ `toSignal()` แทนการ `subscribe` ด้วยมือ ถ้าจำเป็นต้อง subscribe ให้ใช้ `takeUntilDestroyed()`
- State ที่ใช้หลายหน้าให้เก็บใน service ที่ `providedIn: 'root'` และเปิดออกเป็น signal แบบ read-only (`asReadonly()`)

## Templates

- ใช้ control flow แบบใหม่ `@if`, `@for` (ต้องมี `track`), `@switch`, `@defer` ห้ามใช้ `*ngIf`/`*ngFor`
- ห้ามเรียก function ที่คำนวณหนักใน template ให้ใช้ `computed()` แทน
- ใช้ `[class.x]`/`[style.x]` แทน `ngClass`/`ngStyle` ถ้าทำได้
- รูปภาพใช้ `NgOptimizedImage` (`ngSrc`)

## Routing

- หน้าฟีเจอร์ต้อง lazy load: `loadComponent` / `loadChildren` ใน `app.routes.ts`
- Guard และ resolver เขียนเป็น function (`CanActivateFn`) ไม่ใช่ class
- เก็บ routes ของแต่ละฟีเจอร์ไว้ในโฟลเดอร์ของฟีเจอร์นั้น (`<feature>.routes.ts`)

## Forms

- ใช้ Reactive Forms แบบ typed (`FormBuilder.nonNullable`) และแสดง validation error ข้างช่องกรอก
- ฟอร์มต้องใช้ได้ด้วย keyboard และทุกช่องต้องมี `<label>`

## โครงสร้างโฟลเดอร์ (feature-based)

```text
src/app/
  core/          service/guard/interceptor ระดับแอป (ใช้ครั้งเดียว)
  shared/        UI component, pipe, directive ที่ใช้ซ้ำ ไม่ผูกกับฟีเจอร์
  features/
    <feature>/   component, service, model, routes ของฟีเจอร์นั้น
```

- ตั้งชื่อไฟล์ตาม style guide v20+: `course-list.ts`, `course-list.html`, `course.service.ts`, `course.model.ts`, `auth.guard.ts`
  (component ไม่มี suffix `.component` เหมือน `app.ts`)
- selector ใช้ prefix `app-` และเป็น kebab-case

## Styling (Tailwind 4)

- ใช้ utility class ของ Tailwind เป็นหลัก ส่วน CSS ของ component ใช้เฉพาะสิ่งที่ Tailwind ทำไม่ได้
- Design token (สี, font, spacing) กำหนดผ่าน `@theme` ใน `src/styles.css` ห้าม hard-code ค่าสีซ้ำๆ หลายที่
- Tailwind 4 ไม่มี `tailwind.config.js` ห้ามสร้างขึ้นมา
- ต้อง responsive (mobile → tablet → desktop) และ contrast ผ่าน WCAG AA
