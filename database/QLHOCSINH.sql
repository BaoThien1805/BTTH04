IF DB_ID(N'QLHOCSINH_BTTH02') IS NULL
    CREATE DATABASE QLHOCSINH_BTTH02;
GO

USE QLHOCSINH_BTTH02;
GO

IF OBJECT_ID(N'dbo.LOP', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LOP
    (
        MaLop varchar(10) NOT NULL CONSTRAINT PK_LOP PRIMARY KEY,
        TenLop nvarchar(50) NOT NULL
    );
END;
GO

IF OBJECT_ID(N'dbo.HOCSINH', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HOCSINH
    (
        MaHS varchar(20) NOT NULL CONSTRAINT PK_HOCSINH PRIMARY KEY,
        HoTen nvarchar(50) NOT NULL,
        GioiTinh bit NOT NULL,
        NgaySinh datetime NOT NULL,
        DiaChi nvarchar(150) NULL,
        DiemTB float NOT NULL,
        MaLop varchar(10) NOT NULL,
        CONSTRAINT FK_HOCSINH_LOP FOREIGN KEY (MaLop) REFERENCES dbo.LOP(MaLop),
        CONSTRAINT CK_HOCSINH_DIEM CHECK (DiemTB BETWEEN 0 AND 10)
    );
END;
GO

IF COL_LENGTH(N'dbo.HOCSINH', N'MaHS') < 20
    ALTER TABLE dbo.HOCSINH ALTER COLUMN MaHS varchar(20) NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.HOCSINH') AND name=N'IX_HOCSINH_MaLop')
    CREATE INDEX IX_HOCSINH_MaLop ON dbo.HOCSINH(MaLop);
GO
INSERT INTO dbo.LOP (MaLop,TenLop)
SELECT v.MaLop,v.TenLop
FROM (VALUES ('TH4L01',N'Lớp mẫu BTTH04 1'),('TH4L02',N'Lớp mẫu BTTH04 2')) v(MaLop,TenLop)
WHERE NOT EXISTS (SELECT 1 FROM dbo.LOP l WHERE l.MaLop=v.MaLop);
GO
INSERT INTO dbo.HOCSINH(MaHS,HoTen,GioiTinh,NgaySinh,DiaChi,DiemTB,MaLop)
SELECT v.MaHS,v.HoTen,v.GioiTinh,CONVERT(datetime,'20050101',112),N'Địa chỉ giả lập',v.DiemTB,v.MaLop
FROM (VALUES
 ('TH4HS01',N'Học sinh mẫu 01',1,8.5,'TH4L01'),
 ('TH4HS02',N'Học sinh mẫu 02',0,7.0,'TH4L01'),
 ('TH4HS03',N'Học sinh mẫu 03',1,9.0,'TH4L02'),
 ('TH4HS04',N'Học sinh mẫu 04',0,5.5,'TH4L02'),
 ('TH4HS05',N'Học sinh mẫu 05',1,6.5,'TH4L02')
) v(MaHS,HoTen,GioiTinh,DiemTB,MaLop)
WHERE NOT EXISTS (SELECT 1 FROM dbo.HOCSINH h WHERE h.MaHS=v.MaHS);
GO
