-- ตรวจสอบรายการก่อนแก้ไข ข้อมูลจะยังไม่ถูกเปลี่ยนจากคำสั่งนี้
SELECT
    [course_id],
    [course_code],
    [course_name_th]
FROM [Course]
WHERE [course_type] = 1
  AND [course_code] IN (N'0', N'1', N'2');

-- หลังจากยืนยันว่ารหัส 0, 1 และ 2 เป็นรหัสปลอมจริงแล้ว
-- ให้เอา comment ออกจาก transaction ด้านล่างและรันด้วยตนเอง
-- BEGIN TRANSACTION;
--
-- UPDATE [Course]
-- SET [course_code] = NULL
-- WHERE [course_type] = 1
--   AND [course_code] IN (N'0', N'1', N'2');
--
-- SELECT
--     [course_id],
--     [course_code],
--     [course_name_th]
-- FROM [Course]
-- WHERE [course_type] = 1;
--
-- COMMIT TRANSACTION;
