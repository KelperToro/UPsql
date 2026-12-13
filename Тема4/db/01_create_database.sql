-- sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -f 65001 -v DatabaseName=StudentsDb -i db/01_create_database.sql
USE master;
SET NOCOUNT ON;

DECLARE @lockResult int;
EXEC @lockResult = sys.sp_getapplock
    @Resource = N'UP02.GradeApp:$(DatabaseName)',
    @LockMode = 'Exclusive',
    @LockOwner = 'Session',
    @LockTimeout = 15000;
IF @lockResult < 0
    THROW 51010, N'Не удалось получить блокировку инициализации базы.', 1;

-- Имена файлов помечают каталог с момента CREATE DATABASE. Это позволяет
-- продолжить установку после прерванного запуска, сохранив одноимённые базы.
DECLARE @dataName sysname = N'$(DatabaseName)_UP02GradeApp_F942';
DECLARE @logName sysname = @dataName + N'_Log';
IF DB_ID(N'$(DatabaseName)') IS NULL
BEGIN
    DECLARE @dataPath nvarchar(4000) = CONVERT(nvarchar(4000), SERVERPROPERTY('InstanceDefaultDataPath'));
    DECLARE @logPath nvarchar(4000) = CONVERT(nvarchar(4000), SERVERPROPERTY('InstanceDefaultLogPath'));
    IF @dataPath IS NULL OR @logPath IS NULL
        THROW 51010, N'Не удалось определить пути к файлам SQL Server.', 1;
    IF RIGHT(@dataPath, 1) <> N'\' SET @dataPath += N'\';
    IF RIGHT(@logPath, 1) <> N'\' SET @logPath += N'\';

    DECLARE @create nvarchar(max) = N'CREATE DATABASE [$(DatabaseName)] ON PRIMARY (NAME = '
        + QUOTENAME(@dataName) + N', FILENAME = N'''
        + REPLACE(@dataPath + @dataName + N'.mdf', N'''', N'''''')
        + N''') LOG ON (NAME = ' + QUOTENAME(@logName) + N', FILENAME = N'''
        + REPLACE(@logPath + @logName + N'.ldf', N'''', N'''''') + N''')';
    EXEC sys.sp_executesql @create;
END;

IF NOT EXISTS (
    SELECT 1 FROM sys.master_files
    WHERE database_id = DB_ID(N'$(DatabaseName)') AND file_id = 1 AND name = @dataName
)
OR NOT EXISTS (
    SELECT 1 FROM sys.master_files
    WHERE database_id = DB_ID(N'$(DatabaseName)') AND type = 1 AND name = @logName
)
    THROW 51011, N'Имя базы уже занято другим приложением. Данные не изменены.', 1;
GO

USE [$(DatabaseName)];
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.UP02GradeAppSchema', N'U') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.UP02GradeAppSchema WHERE SchemaVersion = 1)
    BEGIN
        COMMIT TRANSACTION;
        RETURN;
    END;
    THROW 51012, N'Версия схемы базы данных не поддерживается.', 1;
END;

IF EXISTS (SELECT 1 FROM sys.objects WHERE is_ms_shipped = 0)
    THROW 51011, N'В базе уже есть объекты без отметки приложения. Данные не изменены.', 1;

CREATE TABLE dbo.UP02GradeAppSchema (
    SchemaVersion int NOT NULL PRIMARY KEY
);

CREATE TABLE dbo.Users (
    UserId int IDENTITY PRIMARY KEY,
    Login nvarchar(50) NOT NULL UNIQUE,
    FullName nvarchar(120) NOT NULL,
    Role varchar(20) NOT NULL CONSTRAINT CK_Users_Role CHECK (Role IN ('Administrator', 'Teacher')),
    PasswordSalt binary(16) NOT NULL,
    PasswordHash binary(32) NOT NULL,
    PasswordIterations int NOT NULL CONSTRAINT CK_Users_Iterations CHECK (PasswordIterations >= 600000)
);

CREATE TABLE dbo.Groups (
    GroupId int IDENTITY PRIMARY KEY,
    GroupName nvarchar(40) NOT NULL UNIQUE
);

CREATE TABLE dbo.Students (
    StudentId int IDENTITY PRIMARY KEY,
    GroupId int NOT NULL REFERENCES dbo.Groups(GroupId),
    LastName nvarchar(100) NOT NULL,
    FirstName nvarchar(100) NOT NULL,
    MiddleName nvarchar(100) NULL,
    BirthDate date NOT NULL,
    CONSTRAINT CK_Students_Names CHECK (LEN(LTRIM(LastName)) > 0 AND LEN(LTRIM(FirstName)) > 0),
    CONSTRAINT CK_Students_BirthDate CHECK (BirthDate >= CONVERT(date, '17530101', 112))
);
CREATE INDEX IX_Students_GroupId ON dbo.Students(GroupId);

CREATE TABLE dbo.Subjects (
    SubjectId int IDENTITY PRIMARY KEY,
    SubjectName nvarchar(120) NOT NULL UNIQUE
);

CREATE TABLE dbo.Grades (
    GradeId int IDENTITY PRIMARY KEY,
    StudentId int NOT NULL REFERENCES dbo.Students(StudentId) ON DELETE CASCADE,
    SubjectId int NOT NULL REFERENCES dbo.Subjects(SubjectId),
    GradeValue int NOT NULL CONSTRAINT CK_Grades_Value CHECK (GradeValue BETWEEN 2 AND 5),
    GradeDate date NOT NULL DEFAULT (CONVERT(date, SYSDATETIME())),
    CONSTRAINT UQ_Grades_Student_Subject UNIQUE (StudentId, SubjectId)
);

EXEC sys.sp_executesql N'CREATE VIEW dbo.vwGradesFull AS
    SELECT g.GradeId, s.StudentId, sub.SubjectId, groups.GroupName,
           CONCAT(s.LastName, N'' '', s.FirstName, N'' '' + s.MiddleName) AS StudentName,
           sub.SubjectName, g.GradeValue, g.GradeDate
    FROM dbo.Grades AS g
    JOIN dbo.Students AS s ON s.StudentId = g.StudentId
    JOIN dbo.Groups AS groups ON groups.GroupId = s.GroupId
    JOIN dbo.Subjects AS sub ON sub.SubjectId = g.SubjectId;';

-- Проверочные значения PBKDF2-HMAC-SHA256 с разными солями.
INSERT INTO dbo.Users (Login, FullName, Role, PasswordSalt, PasswordHash, PasswordIterations)
VALUES (N'admin', N'Администратор', 'Administrator',
        0x385651AF97251A2D3BD2532D039E93A8, 0xE07D5090F14391CF155BADC60C99218B2E3B9248946F70C8BB2350DD87772086, 600000),
       (N'teacher', N'Преподаватель', 'Teacher',
        0x65EB30FFD45F9EE433CF130085C1E4D4, 0x1730D0BBC1D278ACD82558723E1F08E89EF4592778F04927443AA0B5F266E0C0, 600000);

INSERT INTO dbo.Groups (GroupName) VALUES (N'ИС-41'), (N'ИС-42');
INSERT INTO dbo.Subjects (SubjectName) VALUES (N'Базы данных'), (N'Программирование'), (N'Компьютерные сети');

INSERT INTO dbo.Students (GroupId, LastName, FirstName, MiddleName, BirthDate)
SELECT gr.GroupId, demo.LastName, demo.FirstName, demo.MiddleName, demo.BirthDate
FROM (VALUES
    (N'ИС-41', N'Белоусов', N'Лев', N'Андреевич', DATEFROMPARTS(2006, 9, 18)),
    (N'ИС-41', N'Воронова', N'Алёна', N'Денисовна', DATEFROMPARTS(2006, 2, 8)),
    (N'ИС-42', N'Сафин', N'Тимур', N'Романович', DATEFROMPARTS(2005, 6, 21)),
    (N'ИС-42', N'Шишкина', N'София', N'Ильинична', DATEFROMPARTS(2006, 1, 24))
) AS demo (GroupName, LastName, FirstName, MiddleName, BirthDate)
JOIN dbo.Groups AS gr ON gr.GroupName = demo.GroupName;

INSERT INTO dbo.Grades (StudentId, SubjectId, GradeValue)
SELECT s.StudentId, sub.SubjectId, demo.GradeValue
FROM (VALUES (N'Белоусов', N'Базы данных', 5), (N'Белоусов', N'Программирование', 4),
             (N'Воронова', N'Базы данных', 4), (N'Сафин', N'Компьютерные сети', 3)
) AS demo (LastName, SubjectName, GradeValue)
JOIN dbo.Students AS s ON s.LastName = demo.LastName
JOIN dbo.Subjects AS sub ON sub.SubjectName = demo.SubjectName;

INSERT INTO dbo.UP02GradeAppSchema (SchemaVersion) VALUES (1);
COMMIT TRANSACTION;
GO

USE master;
EXEC sys.sp_releaseapplock @Resource = N'UP02.GradeApp:$(DatabaseName)', @LockOwner = 'Session';
