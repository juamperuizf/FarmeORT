/*
  FarmeORT - Batallas de Aura (DA2 - Obligatorio 2)
  Script: BASE CON DATOS DE PRUEBA

  Crea la base de datos FarmeOrt (esquema completo, igual que FarmeOrt_BaseVacia.sql, con el
  administrador y la regla de ELO Estandar) y la carga con un escenario de demostracion generado
  usando la propia API, por lo que la auditoria y el ELO quedan calculados por la aplicacion:

    Usuarios (todos con la contrasena FarmeOrt.Test2026!, salvo el administrador)
      Administrador : admin@FarmeOrt.test            contrasena admin.FarmeOrt2026
      Organizadores : valentina.suarez@farmeort.test (valesuarez), martin.techera@farmeort.test (martintech)
      Jugadores     : lucia.fernandez@farmeort.test (luciaf), santiago.rodriguez@farmeort.test (santir),
                      camila.pereira@farmeort.test (camip), mateo.gonzalez@farmeort.test (mateog),
                      sofia.martinez@farmeort.test (sofiam), joaquin.silva@farmeort.test (joaquins),
                      valeria.costa@farmeort.test (valec), nicolas.ferreira@farmeort.test (nicof)
      Usuario dado de baja (inactivo): tomas.alvarez@farmeort.test (tomasa)

    Reglas de ELO : Estandar (K 32), Competitiva (K 48), Amistosa (K 16), Exhibicion (K 0).

    Habilidades : 10 (una inactiva: Antigua Senda). Dos importadas con el importador json y una con
                  el importador xml. Declaradas por los jugadores.

    Torneos
      LIGAAURA       En curso     8 jugadores, regla Competitiva, obligatoria Rayo Sonico. Fue suspendido
                                  y reanudado. Ronda 1: una batalla resuelta por arbitraje, otra por
                                  abandono, una en arbitraje y una pendiente con el turno de luciaf.
      RELAMPAGO01    Suspendido   4 jugadores, obligatoria Llama de Aura, motivo registrado. Una batalla
                                  resuelta y otra pendiente (no cuenta como turno de luciaf).
      FUNDADORES26   Finalizado   dos rondas, campeon mateog.
      INVIERNO2026   Cancelado    con inscripciones canceladas.
      COPAPRIMAVERA  Abierto      regla cambiada a Amistosa, obligatoria Llama de Aura, 5 inscripciones
                                  aceptadas y 1 cancelada.
      VERANO2027     Abierto      regla Exhibicion, sin inscripciones.

    El ranking queda calculado con las batallas resueltas y la auditoria registra las altas,
    modificaciones y cambios de estado de skills y torneos.

  El script es idempotente: si los datos ya estan cargados no los vuelve a insertar.
  El archivo esta en UTF-8 (con BOM) porque el nombre de la regla Estandar lleva tilde.

  Uso: ejecutarlo en SQL Server Management Studio / Azure Data Studio, o con
  sqlcmd -S <servidor> -U <usuario> -P <clave> -C -b -i FarmeOrt_BaseConDatosDePrueba.sql
*/
IF DB_ID(N'FarmeOrt') IS NULL
BEGIN
    CREATE DATABASE [FarmeOrt];
END;
GO

USE [FarmeOrt];
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260921193322_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Surname] nvarchar(max) NOT NULL,
        [Email] nvarchar(450) NOT NULL,
        [Nickname] nvarchar(450) NOT NULL,
        [PasswordHash] nvarchar(max) NOT NULL,
        [Birthday] date NOT NULL,
        [Role] int NOT NULL,
        [Elo] int NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260921193322_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260921193322_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Nickname] ON [Users] ([Nickname]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260921193322_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260921193322_InitialCreate', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926175526_AddTournament'
)
BEGIN
    CREATE TABLE [Tournaments] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(450) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [StartDate] datetime2 NOT NULL,
        [EndDate] datetime2 NOT NULL,
        [Capacity] int NOT NULL,
        [OrganizerId] uniqueidentifier NOT NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_Tournaments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Tournaments_Users_OrganizerId] FOREIGN KEY ([OrganizerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926175526_AddTournament'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Tournaments_Code] ON [Tournaments] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926175526_AddTournament'
)
BEGIN
    CREATE INDEX [IX_Tournaments_OrganizerId] ON [Tournaments] ([OrganizerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926175526_AddTournament'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260926175526_AddTournament', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926203406_AddSkills'
)
BEGIN
    CREATE TABLE [Skills] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(450) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [Category] nvarchar(max) NOT NULL,
        [Difficulty] int NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Skills] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926203406_AddSkills'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Skills_Code] ON [Skills] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926203406_AddSkills'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260926203406_AddSkills', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260929211641_AddPlayerSkills'
)
BEGIN
    CREATE TABLE [PlayerSkills] (
        [PlayerId] uniqueidentifier NOT NULL,
        [SkillId] uniqueidentifier NOT NULL,
        [MasteryLevel] int NOT NULL,
        [DeclaredAt] date NOT NULL,
        CONSTRAINT [PK_PlayerSkills] PRIMARY KEY ([PlayerId], [SkillId]),
        CONSTRAINT [FK_PlayerSkills_Skills_SkillId] FOREIGN KEY ([SkillId]) REFERENCES [Skills] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_PlayerSkills_Users_PlayerId] FOREIGN KEY ([PlayerId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260929211641_AddPlayerSkills'
)
BEGIN
    CREATE INDEX [IX_PlayerSkills_SkillId] ON [PlayerSkills] ([SkillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260929211641_AddPlayerSkills'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260929211641_AddPlayerSkills', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930065127_AddRequiredSkillsAndEnrollments'
)
BEGIN
    CREATE TABLE [Enrollments] (
        [Id] uniqueidentifier NOT NULL,
        [PlayerId] uniqueidentifier NOT NULL,
        [TournamentId] uniqueidentifier NOT NULL,
        [RegisteredAt] datetime2 NOT NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_Enrollments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Enrollments_Tournaments_TournamentId] FOREIGN KEY ([TournamentId]) REFERENCES [Tournaments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Enrollments_Users_PlayerId] FOREIGN KEY ([PlayerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930065127_AddRequiredSkillsAndEnrollments'
)
BEGIN
    CREATE TABLE [RequiredSkills] (
        [RequiredSkillsId] uniqueidentifier NOT NULL,
        [TournamentId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_RequiredSkills] PRIMARY KEY ([RequiredSkillsId], [TournamentId]),
        CONSTRAINT [FK_RequiredSkills_Skills_RequiredSkillsId] FOREIGN KEY ([RequiredSkillsId]) REFERENCES [Skills] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_RequiredSkills_Tournaments_TournamentId] FOREIGN KEY ([TournamentId]) REFERENCES [Tournaments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930065127_AddRequiredSkillsAndEnrollments'
)
BEGIN
    CREATE INDEX [IX_Enrollments_PlayerId] ON [Enrollments] ([PlayerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930065127_AddRequiredSkillsAndEnrollments'
)
BEGIN
    CREATE INDEX [IX_Enrollments_TournamentId] ON [Enrollments] ([TournamentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930065127_AddRequiredSkillsAndEnrollments'
)
BEGIN
    CREATE INDEX [IX_RequiredSkills_TournamentId] ON [RequiredSkills] ([TournamentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930065127_AddRequiredSkillsAndEnrollments'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260930065127_AddRequiredSkillsAndEnrollments', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930214933_AddAcceptedEnrollmentIndex'
)
BEGIN
    DROP INDEX [IX_Enrollments_TournamentId] ON [Enrollments];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930214933_AddAcceptedEnrollmentIndex'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Enrollments_TournamentId_PlayerId] ON [Enrollments] ([TournamentId], [PlayerId]) WHERE [Status] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930214933_AddAcceptedEnrollmentIndex'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260930214933_AddAcceptedEnrollmentIndex', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE TABLE [Rounds] (
        [Id] uniqueidentifier NOT NULL,
        [TournamentId] uniqueidentifier NOT NULL,
        [Number] int NOT NULL,
        CONSTRAINT [PK_Rounds] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Rounds_Tournaments_TournamentId] FOREIGN KEY ([TournamentId]) REFERENCES [Tournaments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE TABLE [Battles] (
        [Id] uniqueidentifier NOT NULL,
        [RoundId] uniqueidentifier NOT NULL,
        [PlayerAId] uniqueidentifier NOT NULL,
        [PlayerBId] uniqueidentifier NOT NULL,
        [StartingPlayerId] uniqueidentifier NOT NULL,
        [CurrentPlayerId] uniqueidentifier NOT NULL,
        [Status] int NOT NULL,
        [WinnerId] uniqueidentifier NULL,
        CONSTRAINT [PK_Battles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Battles_Rounds_RoundId] FOREIGN KEY ([RoundId]) REFERENCES [Rounds] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Battles_Users_CurrentPlayerId] FOREIGN KEY ([CurrentPlayerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Battles_Users_PlayerAId] FOREIGN KEY ([PlayerAId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Battles_Users_PlayerBId] FOREIGN KEY ([PlayerBId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Battles_Users_StartingPlayerId] FOREIGN KEY ([StartingPlayerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Battles_Users_WinnerId] FOREIGN KEY ([WinnerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE INDEX [IX_Battles_CurrentPlayerId] ON [Battles] ([CurrentPlayerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE INDEX [IX_Battles_PlayerAId] ON [Battles] ([PlayerAId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE INDEX [IX_Battles_PlayerBId] ON [Battles] ([PlayerBId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE INDEX [IX_Battles_RoundId] ON [Battles] ([RoundId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE INDEX [IX_Battles_StartingPlayerId] ON [Battles] ([StartingPlayerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE INDEX [IX_Battles_WinnerId] ON [Battles] ([WinnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Rounds_TournamentId_Number] ON [Rounds] ([TournamentId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261001233315_AddRoundsAndBattles', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002175343_AddSkillLaunches'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Battles]') AND [c].[name] = N'CurrentPlayerId');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Battles] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Battles] ALTER COLUMN [CurrentPlayerId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002175343_AddSkillLaunches'
)
BEGIN
    CREATE TABLE [SkillLaunches] (
        [Id] uniqueidentifier NOT NULL,
        [BattleId] uniqueidentifier NOT NULL,
        [TurnNumber] int NOT NULL,
        [PlayerId] uniqueidentifier NOT NULL,
        [SkillId] uniqueidentifier NOT NULL,
        [LaunchedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SkillLaunches] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SkillLaunches_Battles_BattleId] FOREIGN KEY ([BattleId]) REFERENCES [Battles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_SkillLaunches_Skills_SkillId] FOREIGN KEY ([SkillId]) REFERENCES [Skills] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SkillLaunches_Users_PlayerId] FOREIGN KEY ([PlayerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002175343_AddSkillLaunches'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SkillLaunches_BattleId_TurnNumber] ON [SkillLaunches] ([BattleId], [TurnNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002175343_AddSkillLaunches'
)
BEGIN
    CREATE INDEX [IX_SkillLaunches_PlayerId] ON [SkillLaunches] ([PlayerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002175343_AddSkillLaunches'
)
BEGIN
    CREATE INDEX [IX_SkillLaunches_SkillId] ON [SkillLaunches] ([SkillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002175343_AddSkillLaunches'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261002175343_AddSkillLaunches', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002203223_AddBattleResolution'
)
BEGIN
    ALTER TABLE [Battles] ADD [Comment] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002203223_AddBattleResolution'
)
BEGIN
    ALTER TABLE [Battles] ADD [EloChangePlayerA] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002203223_AddBattleResolution'
)
BEGIN
    ALTER TABLE [Battles] ADD [EloChangePlayerB] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002203223_AddBattleResolution'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261002203223_AddBattleResolution', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261003153125_AddUserIsActive'
)
BEGIN
    ALTER TABLE [Users] ADD [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261003153125_AddUserIsActive'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261003153125_AddUserIsActive', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004010408_AddTournamentChampion'
)
BEGIN
    ALTER TABLE [Tournaments] ADD [ChampionId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004010408_AddTournamentChampion'
)
BEGIN
    CREATE INDEX [IX_Tournaments_ChampionId] ON [Tournaments] ([ChampionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004010408_AddTournamentChampion'
)
BEGIN
    ALTER TABLE [Tournaments] ADD CONSTRAINT [FK_Tournaments_Users_ChampionId] FOREIGN KEY ([ChampionId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004010408_AddTournamentChampion'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261004010408_AddTournamentChampion', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005223119_AddDefaultAdministrator'
)
BEGIN
    INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash],
        [Birthday], [Role], [Elo], [IsActive])
    SELECT 'e861d0dc-e5d5-415d-9703-1033b55eb3c5', 'FarmeOrt', 'Administrator',
        'admin@FarmeOrt.test', 'admin',
        '600000.jTZ50+jrYF6oH39n0o23fA==.u137ZReUnRXwdxz5k+4NHOcVuZfP9LwKDM5AjI7ah4Y=',
        '1990-01-01', 2, 1200, 1
    WHERE NOT EXISTS (
        SELECT 1 FROM [Users] WHERE [Role] = 2 AND [IsActive] = 1
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005223119_AddDefaultAdministrator'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261005223119_AddDefaultAdministrator', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106193032_AddEloRules'
)
BEGIN
    ALTER TABLE [Tournaments] ADD [EloRuleId] uniqueidentifier NOT NULL DEFAULT '6f1f2a54-3b0e-4d57-9a38-0c7f4b6f2d11';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106193032_AddEloRules'
)
BEGIN
    CREATE TABLE [EloRules] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(30) NOT NULL,
        [KFactor] int NOT NULL,
        CONSTRAINT [PK_EloRules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106193032_AddEloRules'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'KFactor', N'Name') AND [object_id] = OBJECT_ID(N'[EloRules]'))
        SET IDENTITY_INSERT [EloRules] ON;
    EXEC(N'INSERT INTO [EloRules] ([Id], [KFactor], [Name])
    VALUES (''6f1f2a54-3b0e-4d57-9a38-0c7f4b6f2d11'', 32, N''Estándar'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'KFactor', N'Name') AND [object_id] = OBJECT_ID(N'[EloRules]'))
        SET IDENTITY_INSERT [EloRules] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106193032_AddEloRules'
)
BEGIN
    CREATE INDEX [IX_Tournaments_EloRuleId] ON [Tournaments] ([EloRuleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106193032_AddEloRules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EloRules_Name] ON [EloRules] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106193032_AddEloRules'
)
BEGIN
    ALTER TABLE [Tournaments] ADD CONSTRAINT [FK_Tournaments_EloRules_EloRuleId] FOREIGN KEY ([EloRuleId]) REFERENCES [EloRules] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106193032_AddEloRules'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261106193032_AddEloRules', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109033321_AddTournamentSuspension'
)
BEGIN
    ALTER TABLE [Tournaments] ADD [SuspensionReason] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109033321_AddTournamentSuspension'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109033321_AddTournamentSuspension', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261110024620_AddAuditEntries'
)
BEGIN
    CREATE TABLE [AuditEntries] (
        [Id] uniqueidentifier NOT NULL,
        [OccurredAt] datetime2 NOT NULL,
        [Entity] nvarchar(20) NOT NULL,
        [EntityId] uniqueidentifier NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [UserNickname] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_AuditEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AuditEntries_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261110024620_AddAuditEntries'
)
BEGIN
    CREATE INDEX [IX_AuditEntries_Entity_EntityId_OccurredAt] ON [AuditEntries] ([Entity], [EntityId], [OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261110024620_AddAuditEntries'
)
BEGIN
    CREATE INDEX [IX_AuditEntries_UserId] ON [AuditEntries] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261110024620_AddAuditEntries'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261110024620_AddAuditEntries', N'10.0.12');
END;

COMMIT;
GO



-- ======================================================================
-- Datos de prueba
-- ======================================================================
SET XACT_ABORT ON;
GO

IF EXISTS (SELECT 1 FROM [Users] WHERE [Nickname] = N'luciaf')
BEGIN
    PRINT N'Los datos de prueba ya estan cargados; no se vuelven a insertar.';
END
ELSE
BEGIN
BEGIN TRANSACTION;

-- Users (11)
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('88FBDB78-9ADF-4B46-9FA1-90AF42ABCD06', N'Martin', N'Techera', N'martin.techera@farmeort.test', N'martintech', N'600000.1QfBiJZjKXWhnYRvdeG+uw==.weAi94jCV8OH65pkoFfyLyrxf56xnFQPqBKgGdPy5oc=', '1985-09-30', 1, 1200, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('51D336DF-1E18-4986-AF11-026624564782', N'Valentina', N'Suarez', N'valentina.suarez@farmeort.test', N'valesuarez', N'600000.xNNDCpej5XqekKbdrkT+yg==.IsA3WyDGFiDCTDUEV0eK/RouFtYghfxU4wrdUkMWC2c=', '1988-04-12', 1, 1200, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('134C3D8D-EA9B-470F-826C-FFDADA07A5F2', N'Camila', N'Pereira', N'camila.pereira@farmeort.test', N'camip', N'600000.Prio1lXGqUVZ9UuihL/qZA==.bXi2X7m6UNhkEJ43Ojoemr9bjKmibyJ0m+9va+jZf2o=', '2003-11-05', 0, 1161, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('BC665E69-5EAC-418E-8249-8D7CE4E10541', N'Joaquin', N'Silva', N'joaquin.silva@farmeort.test', N'joaquins', N'600000.AYfXHotESZrRSID5GqADGA==.qxd6IX7rQDQitjBB4SNu5WmZrMHkz9dojgS+sBnL7Yw=', '2000-12-02', 0, 1184, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('9C470C02-30A8-4453-B95B-3E25DE23AC3E', N'Lucia', N'Fernandez', N'lucia.fernandez@farmeort.test', N'luciaf', N'600000.jagz8RR7wK7Y5rDb7ik7Qw==.ocHQNetBSQuOixohzzVfsaj49tQZCVvDwe9kZC3n860=', '1999-02-14', 0, 1200, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', N'Mateo', N'Gonzalez', N'mateo.gonzalez@farmeort.test', N'mateog', N'600000.WARx3DSOYAUjRrXKB1yruQ==.n0nVOk5ciDLP5uM67mo56QvefQZZaH1b5o+t5f+2mks=', '1997-01-30', 0, 1205, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('0DEE8E96-09C1-4896-9991-50A4D5C4648F', N'Nicolas', N'Ferreira', N'nicolas.ferreira@farmeort.test', N'nicof', N'600000.d/fdbekXpxQLAC/VIvxnnw==.6WWs7IK1BeXYv5rm/JNE89SAA/Jxajj8bxlkNPQPpgw=', '2002-03-27', 0, 1223, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('69D8F38C-2421-4C5B-ACBF-9851F2BBD033', N'Santiago', N'Rodriguez', N'santiago.rodriguez@farmeort.test', N'santir', N'600000.xvsZLKs3EC86dsmNrTT7eg==.YNW3bnfTKeXh9ww28DkzGPFC14oV0H/OCaXa0uREs+U=', '2001-07-21', 0, 1200, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', N'Sofia', N'Martinez', N'sofia.martinez@farmeort.test', N'sofiam', N'600000.LzVVR3dTHR77o6fra6SBHw==.pZhqGbMzW7vCciJ5CPopFJ9iGUoi3ikxlmviiD/UJmQ=', '2005-05-18', 0, 1211, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('030A3803-125B-4F6F-9654-1342CFAFA394', N'Tomas', N'Alvarez', N'tomas.alvarez@farmeort.test', N'tomasa', N'600000./GzchIajVyTopiBG/zMARA==.UoXMPaBOObqq+I5+makP5MzERmMht4+L1PAUGsYjZxg=', '1994-06-15', 0, 1200, 0);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('3E1D2330-7FD4-4788-943F-00B564F1F064', N'Valeria', N'Costa', N'valeria.costa@farmeort.test', N'valec', N'600000.0z4ybStU/wV9ZFrWdB81hw==.bwnULAezHOPmP4itR2dDhNy2vlj8l0/Yi0mY/po3yZ8=', '1996-08-09', 0, 1216, 1);

-- Skills (10)
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('8DE19077-B9AF-4F94-8DB7-AFA70E458E71', N'ANTIGUASENDA', N'Antigua Senda', N'Tecnica clasica en desuso retirada del catalogo oficial.', N'Tradicional', 3, 0);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('8A404C12-C3B3-4AD2-BC3E-A1B222F3D697', N'ECOSOMBRIO', N'Eco Sombrio', N'Invoca un eco de sombras que confunde al oponente durante un turno.', N'Control', 4, 1);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('F344174B-B9BD-4B66-A3F6-222E852BCA5E', N'ESCUDOAURA', N'Escudo de Aura', N'Levanta una barrera de aura que absorbe el proximo ataque.', N'Defensiva', 2, 1);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('8343480F-F757-439B-904C-A3A5B89C0811', N'FUEGOAURA', N'Llama de Aura', N'Proyecta una llama de aura concentrada contra el rival.', N'Ofensiva', 3, 1);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('4CA22634-41B3-43BC-9BA5-29F9CEC8A244', N'MURODEPIEDRA', N'Muro de Piedra', N'Eleva un muro de roca que bloquea el siguiente ataque.', N'Defensiva', 2, 1);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', N'PASOVELOZ', N'Paso Veloz', N'Desplazamiento instantaneo para esquivar el ataque rival.', N'Movilidad', 2, 1);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', N'RAYOSONICO', N'Rayo Sonico', N'Dispara un rayo de energia a velocidad supersonica.', N'Ofensiva', 4, 1);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('63437527-FEE9-4B27-ADB4-24A3BF892C1F', N'SANACION', N'Sanacion Rapida', N'Recupera parte del aura perdida durante el combate en pocos segundos.', N'Soporte', 2, 1);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('C785E164-5D2D-466C-91A1-4B2CF83F1504', N'TORMENTAGLACIAL', N'Tormenta Glacial', N'Desata una tormenta de hielo que inmoviliza al oponente.', N'Ofensiva', 5, 1);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('21FBE8AD-718E-4121-8173-07185D7449E2', N'VIENTOCORTANTE', N'Viento Cortante', N'Una rafaga de viento afilado que corta la defensa rival.', N'Ofensiva', 3, 1);

-- EloRules (3)
INSERT INTO [EloRules] ([Id], [Name], [KFactor]) VALUES ('1CF0F631-1C50-4D6D-B770-20C12A5C0190', N'Amistosa', 16);
INSERT INTO [EloRules] ([Id], [Name], [KFactor]) VALUES ('C1FA9DC3-8551-4142-9726-8F63480C9839', N'Competitiva', 48);
INSERT INTO [EloRules] ([Id], [Name], [KFactor]) VALUES ('9D0557AC-ED42-442C-A88A-658ABF4683A7', N'Exhibicion', 0);

-- Tournaments (6)
INSERT INTO [Tournaments] ([Id], [Code], [Name], [Description], [StartDate], [EndDate], [Capacity], [OrganizerId], [Status], [ChampionId], [EloRuleId], [SuspensionReason]) VALUES ('1B700901-311D-49C8-B6E9-C155DCE1E649', N'COPAPRIMAVERA', N'Copa Aura Primavera', N'Torneo abierto de la temporada de primavera para jugadores de todos los niveles de FarmeORT.', '2026-12-05T18:00:00', '2026-12-12T18:00:00', 8, '51D336DF-1E18-4986-AF11-026624564782', 0, NULL, '1CF0F631-1C50-4D6D-B770-20C12A5C0190', NULL);
INSERT INTO [Tournaments] ([Id], [Code], [Name], [Description], [StartDate], [EndDate], [Capacity], [OrganizerId], [Status], [ChampionId], [EloRuleId], [SuspensionReason]) VALUES ('11C557BD-126E-4428-868B-AF6F4EC49D7E', N'FUNDADORES26', N'Copa Fundadores', N'Primer torneo oficial de la liga, con eliminacion directa y un unico campeon al final.', '2026-11-11T18:00:00', '2026-11-13T18:00:00', 4, '51D336DF-1E18-4986-AF11-026624564782', 2, 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', '6F1F2A54-3B0E-4D57-9A38-0C7F4B6F2D11', NULL);
INSERT INTO [Tournaments] ([Id], [Code], [Name], [Description], [StartDate], [EndDate], [Capacity], [OrganizerId], [Status], [ChampionId], [EloRuleId], [SuspensionReason]) VALUES ('46413CC2-C905-427F-87EA-B4AB4070B94E', N'INVIERNO2026', N'Copa Invierno', N'Torneo de invierno que fue cancelado antes de comenzar por la administracion de la liga.', '2026-12-01T18:00:00', '2026-12-15T18:00:00', 4, '88FBDB78-9ADF-4B46-9FA1-90AF42ABCD06', 3, NULL, '6F1F2A54-3B0E-4D57-9A38-0C7F4B6F2D11', NULL);
INSERT INTO [Tournaments] ([Id], [Code], [Name], [Description], [StartDate], [EndDate], [Capacity], [OrganizerId], [Status], [ChampionId], [EloRuleId], [SuspensionReason]) VALUES ('BA5DA2A6-7155-4B3D-AE42-32E134E20788', N'LIGAAURA', N'Liga de Aura', N'Liga principal de la temporada para ocho jugadores, con la regla de ELO competitiva.', '2026-11-11T18:00:00', '2026-12-01T18:00:00', 8, '51D336DF-1E18-4986-AF11-026624564782', 1, NULL, 'C1FA9DC3-8551-4142-9726-8F63480C9839', NULL);
INSERT INTO [Tournaments] ([Id], [Code], [Name], [Description], [StartDate], [EndDate], [Capacity], [OrganizerId], [Status], [ChampionId], [EloRuleId], [SuspensionReason]) VALUES ('CFC4B2ED-0560-444E-940C-5F526F474480', N'RELAMPAGO01', N'Torneo Relampago', N'Torneo rapido de cuatro jugadores con una habilidad obligatoria para todos los combates.', '2026-11-11T18:00:00', '2026-11-18T18:00:00', 4, '88FBDB78-9ADF-4B46-9FA1-90AF42ABCD06', 4, NULL, '6F1F2A54-3B0E-4D57-9A38-0C7F4B6F2D11', N'Un jugador reporto problemas de conexion; se revisa antes de continuar.');
INSERT INTO [Tournaments] ([Id], [Code], [Name], [Description], [StartDate], [EndDate], [Capacity], [OrganizerId], [Status], [ChampionId], [EloRuleId], [SuspensionReason]) VALUES ('58CA1640-37D0-48F5-A2D0-FDD86ACAEAB1', N'VERANO2027', N'Desafio de Verano', N'Gran desafio de verano con cupo para dieciseis jugadores, todavia sin inscripciones.', '2027-01-10T18:00:00', '2027-01-31T18:00:00', 16, '88FBDB78-9ADF-4B46-9FA1-90AF42ABCD06', 0, NULL, '9D0557AC-ED42-442C-A88A-658ABF4683A7', NULL);

-- RequiredSkills (3)
INSERT INTO [RequiredSkills] ([RequiredSkillsId], [TournamentId]) VALUES ('EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788');
INSERT INTO [RequiredSkills] ([RequiredSkillsId], [TournamentId]) VALUES ('8343480F-F757-439B-904C-A3A5B89C0811', 'CFC4B2ED-0560-444E-940C-5F526F474480');
INSERT INTO [RequiredSkills] ([RequiredSkillsId], [TournamentId]) VALUES ('8343480F-F757-439B-904C-A3A5B89C0811', '1B700901-311D-49C8-B6E9-C155DCE1E649');

-- PlayerSkills (50)
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('3E1D2330-7FD4-4788-943F-00B564F1F064', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', 4, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('3E1D2330-7FD4-4788-943F-00B564F1F064', '63437527-FEE9-4B27-ADB4-24A3BF892C1F', 1, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('3E1D2330-7FD4-4788-943F-00B564F1F064', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', 5, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('3E1D2330-7FD4-4788-943F-00B564F1F064', '8A404C12-C3B3-4AD2-BC3E-A1B222F3D697', 2, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('3E1D2330-7FD4-4788-943F-00B564F1F064', '8343480F-F757-439B-904C-A3A5B89C0811', 2, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('3E1D2330-7FD4-4788-943F-00B564F1F064', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', 3, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('9C470C02-30A8-4453-B95B-3E25DE23AC3E', '21FBE8AD-718E-4121-8173-07185D7449E2', 2, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('9C470C02-30A8-4453-B95B-3E25DE23AC3E', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', 3, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('9C470C02-30A8-4453-B95B-3E25DE23AC3E', '63437527-FEE9-4B27-ADB4-24A3BF892C1F', 5, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('9C470C02-30A8-4453-B95B-3E25DE23AC3E', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', 4, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('9C470C02-30A8-4453-B95B-3E25DE23AC3E', 'C785E164-5D2D-466C-91A1-4B2CF83F1504', 1, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('9C470C02-30A8-4453-B95B-3E25DE23AC3E', '8343480F-F757-439B-904C-A3A5B89C0811', 1, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('9C470C02-30A8-4453-B95B-3E25DE23AC3E', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', 2, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('0DEE8E96-09C1-4896-9991-50A4D5C4648F', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', 5, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('0DEE8E96-09C1-4896-9991-50A4D5C4648F', '63437527-FEE9-4B27-ADB4-24A3BF892C1F', 2, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('0DEE8E96-09C1-4896-9991-50A4D5C4648F', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', 1, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('0DEE8E96-09C1-4896-9991-50A4D5C4648F', 'C785E164-5D2D-466C-91A1-4B2CF83F1504', 3, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('0DEE8E96-09C1-4896-9991-50A4D5C4648F', '8343480F-F757-439B-904C-A3A5B89C0811', 3, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('0DEE8E96-09C1-4896-9991-50A4D5C4648F', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', 4, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('BC665E69-5EAC-418E-8249-8D7CE4E10541', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', 3, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('BC665E69-5EAC-418E-8249-8D7CE4E10541', '63437527-FEE9-4B27-ADB4-24A3BF892C1F', 5, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('BC665E69-5EAC-418E-8249-8D7CE4E10541', '4CA22634-41B3-43BC-9BA5-29F9CEC8A244', 1, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('BC665E69-5EAC-418E-8249-8D7CE4E10541', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', 4, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('BC665E69-5EAC-418E-8249-8D7CE4E10541', '8343480F-F757-439B-904C-A3A5B89C0811', 1, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('BC665E69-5EAC-418E-8249-8D7CE4E10541', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', 2, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('69D8F38C-2421-4C5B-ACBF-9851F2BBD033', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', 4, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('69D8F38C-2421-4C5B-ACBF-9851F2BBD033', '63437527-FEE9-4B27-ADB4-24A3BF892C1F', 1, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('69D8F38C-2421-4C5B-ACBF-9851F2BBD033', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', 5, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('69D8F38C-2421-4C5B-ACBF-9851F2BBD033', 'C785E164-5D2D-466C-91A1-4B2CF83F1504', 2, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('69D8F38C-2421-4C5B-ACBF-9851F2BBD033', '8343480F-F757-439B-904C-A3A5B89C0811', 2, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('69D8F38C-2421-4C5B-ACBF-9851F2BBD033', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', 3, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', '21FBE8AD-718E-4121-8173-07185D7449E2', 5, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', 2, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', '63437527-FEE9-4B27-ADB4-24A3BF892C1F', 4, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', 3, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', '8343480F-F757-439B-904C-A3A5B89C0811', 5, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', 1, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', 1, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', '63437527-FEE9-4B27-ADB4-24A3BF892C1F', 3, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', 2, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', 'C785E164-5D2D-466C-91A1-4B2CF83F1504', 4, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', '8A404C12-C3B3-4AD2-BC3E-A1B222F3D697', 5, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', '8343480F-F757-439B-904C-A3A5B89C0811', 4, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', 5, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('134C3D8D-EA9B-470F-826C-FFDADA07A5F2', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', 5, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('134C3D8D-EA9B-470F-826C-FFDADA07A5F2', '63437527-FEE9-4B27-ADB4-24A3BF892C1F', 2, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('134C3D8D-EA9B-470F-826C-FFDADA07A5F2', '4CA22634-41B3-43BC-9BA5-29F9CEC8A244', 3, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('134C3D8D-EA9B-470F-826C-FFDADA07A5F2', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', 1, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('134C3D8D-EA9B-470F-826C-FFDADA07A5F2', '8343480F-F757-439B-904C-A3A5B89C0811', 3, '2026-11-11');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('134C3D8D-EA9B-470F-826C-FFDADA07A5F2', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', 4, '2026-11-11');

-- Enrollments (25)
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('067C3404-72C5-4195-A09C-735F690459FF', 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', '11C557BD-126E-4428-868B-AF6F4EC49D7E', '2026-11-11T19:14:12.0733830', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('032AE4B5-5E80-40B1-BDD0-BE76780B384F', '134C3D8D-EA9B-470F-826C-FFDADA07A5F2', '11C557BD-126E-4428-868B-AF6F4EC49D7E', '2026-11-11T19:14:12.2148970', 2);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('12077FB8-6278-4FE9-856C-6F53002F1EEB', 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', '11C557BD-126E-4428-868B-AF6F4EC49D7E', '2026-11-11T19:14:12.2523410', 2);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('62A50248-13D2-4C95-981D-18B056AA6FB1', '0DEE8E96-09C1-4896-9991-50A4D5C4648F', '11C557BD-126E-4428-868B-AF6F4EC49D7E', '2026-11-11T19:14:12.2878750', 2);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('A8C52CAB-6787-4C1D-8485-047F0994A207', '9C470C02-30A8-4453-B95B-3E25DE23AC3E', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', '2026-11-11T19:14:14.0410760', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('8F2D5728-6D53-437E-B094-DE228CDFEEE0', '69D8F38C-2421-4C5B-ACBF-9851F2BBD033', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', '2026-11-11T19:14:14.0674310', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('485EAFB4-0AB0-46E3-8FC2-F9EAA08D50AF', '134C3D8D-EA9B-470F-826C-FFDADA07A5F2', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', '2026-11-11T19:14:14.0928270', 2);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('7B09A2CC-9613-48FD-87F2-AE9A301445D8', 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', '2026-11-11T19:14:14.1201130', 2);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('A9EDA0A1-56AD-4ABC-B12F-DE6070958354', 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', '2026-11-11T19:14:14.1578150', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('1B4F2751-A955-4410-BDD8-1667D6B33ED4', 'BC665E69-5EAC-418E-8249-8D7CE4E10541', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', '2026-11-11T19:14:14.1957140', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('7BB1BA46-F596-4036-A0C9-7159A5E6D7D7', '3E1D2330-7FD4-4788-943F-00B564F1F064', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', '2026-11-11T19:14:14.2335800', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('791A8E42-A9C4-444E-8273-87238F52D565', '0DEE8E96-09C1-4896-9991-50A4D5C4648F', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', '2026-11-11T19:14:14.2645770', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('5FA8164C-1583-4654-B4DF-5B5A5CC21F53', '9C470C02-30A8-4453-B95B-3E25DE23AC3E', 'CFC4B2ED-0560-444E-940C-5F526F474480', '2026-11-11T19:14:15.5127980', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('F2979D9F-5C12-405D-B9CB-D40A90D8E949', '69D8F38C-2421-4C5B-ACBF-9851F2BBD033', 'CFC4B2ED-0560-444E-940C-5F526F474480', '2026-11-11T19:14:15.5421180', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('D6DD8B8A-70BC-4A2F-8B0F-3C49244C3725', 'BC665E69-5EAC-418E-8249-8D7CE4E10541', 'CFC4B2ED-0560-444E-940C-5F526F474480', '2026-11-11T19:14:15.5702400', 2);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('76705C4B-3FCD-4281-8609-F90540301391', '3E1D2330-7FD4-4788-943F-00B564F1F064', 'CFC4B2ED-0560-444E-940C-5F526F474480', '2026-11-11T19:14:15.6012480', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('90A4411E-180E-4826-9FB0-7BB289906BD2', 'BC665E69-5EAC-418E-8249-8D7CE4E10541', '46413CC2-C905-427F-87EA-B4AB4070B94E', '2026-11-11T19:14:16.4923610', 1);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('B137E70A-507D-4F9E-AEB7-3C766867A0A4', '3E1D2330-7FD4-4788-943F-00B564F1F064', '46413CC2-C905-427F-87EA-B4AB4070B94E', '2026-11-11T19:14:16.5275930', 1);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('89469ED8-BB93-49FB-AA6A-95FC4F769292', '0DEE8E96-09C1-4896-9991-50A4D5C4648F', '46413CC2-C905-427F-87EA-B4AB4070B94E', '2026-11-11T19:14:16.5543120', 1);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('53B09E1E-B784-4985-9719-DE770E70AE82', '9C470C02-30A8-4453-B95B-3E25DE23AC3E', '1B700901-311D-49C8-B6E9-C155DCE1E649', '2026-11-11T19:14:16.7082980', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('C32B7C36-0FA4-45C8-8CCF-4D6C115CE37A', '69D8F38C-2421-4C5B-ACBF-9851F2BBD033', '1B700901-311D-49C8-B6E9-C155DCE1E649', '2026-11-11T19:14:16.7371190', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('1CB60C74-EAA2-46D3-AB3F-47C682F4E15D', '134C3D8D-EA9B-470F-826C-FFDADA07A5F2', '1B700901-311D-49C8-B6E9-C155DCE1E649', '2026-11-11T19:14:16.7587340', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('20518F22-B21C-445A-8988-E8BB535314AE', 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', '1B700901-311D-49C8-B6E9-C155DCE1E649', '2026-11-11T19:14:16.7869340', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('AF286C95-B3DE-4D66-BB94-B12D3180D78A', 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', '1B700901-311D-49C8-B6E9-C155DCE1E649', '2026-11-11T19:14:16.8115810', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('6A279E3D-CA1F-4B72-832A-5E37A1BE025B', 'BC665E69-5EAC-418E-8249-8D7CE4E10541', '1B700901-311D-49C8-B6E9-C155DCE1E649', '2026-11-11T19:14:16.8418970', 1);

-- Rounds (4)
INSERT INTO [Rounds] ([Id], [TournamentId], [Number]) VALUES ('432B3F6A-0EA6-41D7-9E3A-31815DA74CC7', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', 1);
INSERT INTO [Rounds] ([Id], [TournamentId], [Number]) VALUES ('223F0035-1548-437C-A741-C328F5ADDB1C', 'CFC4B2ED-0560-444E-940C-5F526F474480', 1);
INSERT INTO [Rounds] ([Id], [TournamentId], [Number]) VALUES ('E91CA432-9B39-43B9-9C6F-33B5D3F1FAE1', '11C557BD-126E-4428-868B-AF6F4EC49D7E', 1);
INSERT INTO [Rounds] ([Id], [TournamentId], [Number]) VALUES ('ECEB7519-E0CF-4879-B2D8-427F04950252', '11C557BD-126E-4428-868B-AF6F4EC49D7E', 2);

-- Battles (9)
INSERT INTO [Battles] ([Id], [RoundId], [PlayerAId], [PlayerBId], [StartingPlayerId], [CurrentPlayerId], [Status], [WinnerId], [Comment], [EloChangePlayerA], [EloChangePlayerB]) VALUES ('C4432E99-EFD6-4E24-8C0C-03A864831D13', '432B3F6A-0EA6-41D7-9E3A-31815DA74CC7', '3E1D2330-7FD4-4788-943F-00B564F1F064', 'BC665E69-5EAC-418E-8249-8D7CE4E10541', '3E1D2330-7FD4-4788-943F-00B564F1F064', NULL, 1, NULL, NULL, NULL, NULL);
INSERT INTO [Battles] ([Id], [RoundId], [PlayerAId], [PlayerBId], [StartingPlayerId], [CurrentPlayerId], [Status], [WinnerId], [Comment], [EloChangePlayerA], [EloChangePlayerB]) VALUES ('0ED981E5-123B-4BAF-98EC-73861E478440', '432B3F6A-0EA6-41D7-9E3A-31815DA74CC7', '69D8F38C-2421-4C5B-ACBF-9851F2BBD033', '9C470C02-30A8-4453-B95B-3E25DE23AC3E', '9C470C02-30A8-4453-B95B-3E25DE23AC3E', '9C470C02-30A8-4453-B95B-3E25DE23AC3E', 0, NULL, NULL, NULL, NULL);
INSERT INTO [Battles] ([Id], [RoundId], [PlayerAId], [PlayerBId], [StartingPlayerId], [CurrentPlayerId], [Status], [WinnerId], [Comment], [EloChangePlayerA], [EloChangePlayerB]) VALUES ('6E5FD2D0-F4D2-4346-AA54-8AE0E7AB8F76', '432B3F6A-0EA6-41D7-9E3A-31815DA74CC7', 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', NULL, 2, 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', N'Ambos completaron sus lanzamientos; el arbitro dio la victoria por ejecucion.', -27, 27);
INSERT INTO [Battles] ([Id], [RoundId], [PlayerAId], [PlayerBId], [StartingPlayerId], [CurrentPlayerId], [Status], [WinnerId], [Comment], [EloChangePlayerA], [EloChangePlayerB]) VALUES ('8968944E-6173-489E-A29F-9697B8FB44D2', '432B3F6A-0EA6-41D7-9E3A-31815DA74CC7', '0DEE8E96-09C1-4896-9991-50A4D5C4648F', '134C3D8D-EA9B-470F-826C-FFDADA07A5F2', '0DEE8E96-09C1-4896-9991-50A4D5C4648F', NULL, 2, '0DEE8E96-09C1-4896-9991-50A4D5C4648F', N'Abandono: el rival se desconecto y no volvio a la batalla.', 23, -23);
INSERT INTO [Battles] ([Id], [RoundId], [PlayerAId], [PlayerBId], [StartingPlayerId], [CurrentPlayerId], [Status], [WinnerId], [Comment], [EloChangePlayerA], [EloChangePlayerB]) VALUES ('08A7D70E-B735-4EF0-AC39-682BDD8A1E03', 'E91CA432-9B39-43B9-9C6F-33B5D3F1FAE1', '134C3D8D-EA9B-470F-826C-FFDADA07A5F2', 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', NULL, 2, 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', N'Decision arbitral tras los ocho lanzamientos de la semifinal.', -16, 16);
INSERT INTO [Battles] ([Id], [RoundId], [PlayerAId], [PlayerBId], [StartingPlayerId], [CurrentPlayerId], [Status], [WinnerId], [Comment], [EloChangePlayerA], [EloChangePlayerB]) VALUES ('EB1B2AFD-BC0A-4DAE-BDDD-EA455FB21EF8', 'E91CA432-9B39-43B9-9C6F-33B5D3F1FAE1', '0DEE8E96-09C1-4896-9991-50A4D5C4648F', 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', NULL, 2, '0DEE8E96-09C1-4896-9991-50A4D5C4648F', N'Decision arbitral tras los ocho lanzamientos de la semifinal.', 16, -16);
INSERT INTO [Battles] ([Id], [RoundId], [PlayerAId], [PlayerBId], [StartingPlayerId], [CurrentPlayerId], [Status], [WinnerId], [Comment], [EloChangePlayerA], [EloChangePlayerB]) VALUES ('08A49EB0-FA64-4A75-8313-1A16B3E46DA3', 'ECEB7519-E0CF-4879-B2D8-427F04950252', '0DEE8E96-09C1-4896-9991-50A4D5C4648F', 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', '0DEE8E96-09C1-4896-9991-50A4D5C4648F', NULL, 2, 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', N'El rival abandono la final antes de completar sus lanzamientos.', -16, 16);
INSERT INTO [Battles] ([Id], [RoundId], [PlayerAId], [PlayerBId], [StartingPlayerId], [CurrentPlayerId], [Status], [WinnerId], [Comment], [EloChangePlayerA], [EloChangePlayerB]) VALUES ('037068FC-EF9A-4AAF-8B4E-5956EFEEC842', '223F0035-1548-437C-A741-C328F5ADDB1C', '69D8F38C-2421-4C5B-ACBF-9851F2BBD033', '9C470C02-30A8-4453-B95B-3E25DE23AC3E', '9C470C02-30A8-4453-B95B-3E25DE23AC3E', '9C470C02-30A8-4453-B95B-3E25DE23AC3E', 0, NULL, NULL, NULL, NULL);
INSERT INTO [Battles] ([Id], [RoundId], [PlayerAId], [PlayerBId], [StartingPlayerId], [CurrentPlayerId], [Status], [WinnerId], [Comment], [EloChangePlayerA], [EloChangePlayerB]) VALUES ('E0FF304D-2EBD-4B24-9CF4-E862D6778F03', '223F0035-1548-437C-A741-C328F5ADDB1C', '3E1D2330-7FD4-4788-943F-00B564F1F064', 'BC665E69-5EAC-418E-8249-8D7CE4E10541', 'BC665E69-5EAC-418E-8249-8D7CE4E10541', NULL, 2, '3E1D2330-7FD4-4788-943F-00B564F1F064', N'Victoria ajustada decidida por el arbitro del torneo.', 16, -16);

-- SkillLaunches (49)
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('2015DB73-1821-47C1-9DEE-E2EE6421347A', 'C4432E99-EFD6-4E24-8C0C-03A864831D13', 1, '3E1D2330-7FD4-4788-943F-00B564F1F064', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:15.0519500');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('CA6102A5-3045-4DF3-B01A-235D83B32846', 'C4432E99-EFD6-4E24-8C0C-03A864831D13', 2, 'BC665E69-5EAC-418E-8249-8D7CE4E10541', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:15.0942760');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('A664D48F-4024-4D10-AD0D-CCA40216FE62', 'C4432E99-EFD6-4E24-8C0C-03A864831D13', 3, '3E1D2330-7FD4-4788-943F-00B564F1F064', '8343480F-F757-439B-904C-A3A5B89C0811', '2026-11-11T19:14:15.1352390');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('04902F3F-4EB7-4645-8C8D-EE8B9419CAE3', 'C4432E99-EFD6-4E24-8C0C-03A864831D13', 4, 'BC665E69-5EAC-418E-8249-8D7CE4E10541', '8343480F-F757-439B-904C-A3A5B89C0811', '2026-11-11T19:14:15.1724960');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('F2377341-90A5-4FF0-8980-AEE9F4418F22', 'C4432E99-EFD6-4E24-8C0C-03A864831D13', 5, '3E1D2330-7FD4-4788-943F-00B564F1F064', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', '2026-11-11T19:14:15.2148990');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('EC151071-83B8-4351-9981-84A32DB5D9C3', 'C4432E99-EFD6-4E24-8C0C-03A864831D13', 6, 'BC665E69-5EAC-418E-8249-8D7CE4E10541', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', '2026-11-11T19:14:15.2552050');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('42AB8134-54EF-4717-B9BA-138C4F1C93B9', 'C4432E99-EFD6-4E24-8C0C-03A864831D13', 7, '3E1D2330-7FD4-4788-943F-00B564F1F064', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', '2026-11-11T19:14:15.2958140');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('BC2DECD4-3613-4CF0-AC32-078609C05610', 'C4432E99-EFD6-4E24-8C0C-03A864831D13', 8, 'BC665E69-5EAC-418E-8249-8D7CE4E10541', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', '2026-11-11T19:14:15.3359960');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('F2F62D9D-5986-43FD-9AF4-FA7C703806D3', '08A49EB0-FA64-4A75-8313-1A16B3E46DA3', 1, '0DEE8E96-09C1-4896-9991-50A4D5C4648F', '8343480F-F757-439B-904C-A3A5B89C0811', '2026-11-11T19:14:13.5982990');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('99F7EAF1-429C-432F-8AA1-84C73036FDE2', '08A49EB0-FA64-4A75-8313-1A16B3E46DA3', 2, 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', '8343480F-F757-439B-904C-A3A5B89C0811', '2026-11-11T19:14:13.6370240');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('ABF9DCBB-B0E1-40B8-AE34-E009A7CA3494', '08A49EB0-FA64-4A75-8313-1A16B3E46DA3', 3, '0DEE8E96-09C1-4896-9991-50A4D5C4648F', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:13.6778090');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('E46D6594-D977-4C1D-AA90-4B6BCF436BE4', '037068FC-EF9A-4AAF-8B4E-5956EFEEC842', 1, '9C470C02-30A8-4453-B95B-3E25DE23AC3E', '8343480F-F757-439B-904C-A3A5B89C0811', '2026-11-11T19:14:16.3007950');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('E42B2CC8-6682-40DD-84B2-EA534FAE180F', '037068FC-EF9A-4AAF-8B4E-5956EFEEC842', 2, '69D8F38C-2421-4C5B-ACBF-9851F2BBD033', '8343480F-F757-439B-904C-A3A5B89C0811', '2026-11-11T19:14:16.3561690');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('ECBE8CD4-51A5-452C-B572-0D03C2C3CFBC', '08A7D70E-B735-4EF0-AC39-682BDD8A1E03', 1, 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', '8343480F-F757-439B-904C-A3A5B89C0811', '2026-11-11T19:14:13.1040700');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('D934BF03-9D2C-4B2A-A16D-1F7014184243', '08A7D70E-B735-4EF0-AC39-682BDD8A1E03', 2, '134C3D8D-EA9B-470F-826C-FFDADA07A5F2', '8343480F-F757-439B-904C-A3A5B89C0811', '2026-11-11T19:14:13.1418480');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('529C88EB-A259-40DC-ACE4-7420583DCB13', '08A7D70E-B735-4EF0-AC39-682BDD8A1E03', 3, 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:13.1846660');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('F25B0C69-6BFD-4F29-B204-617E595D698E', '08A7D70E-B735-4EF0-AC39-682BDD8A1E03', 4, '134C3D8D-EA9B-470F-826C-FFDADA07A5F2', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:13.2215790');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('78EF5536-F5EE-4D5A-B06F-11F9B2B1F814', '08A7D70E-B735-4EF0-AC39-682BDD8A1E03', 5, 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', '2026-11-11T19:14:13.2727540');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('E3A9B5E4-7E02-41BD-A1BB-A3DAAB2255D1', '08A7D70E-B735-4EF0-AC39-682BDD8A1E03', 6, '134C3D8D-EA9B-470F-826C-FFDADA07A5F2', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', '2026-11-11T19:14:13.3296190');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('6EEE3E60-B116-4691-BA0E-7215C96D6279', '08A7D70E-B735-4EF0-AC39-682BDD8A1E03', 7, 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', '2026-11-11T19:14:13.3735500');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('C59D3D43-5973-4C41-9A98-D18981ACDD48', '08A7D70E-B735-4EF0-AC39-682BDD8A1E03', 8, '134C3D8D-EA9B-470F-826C-FFDADA07A5F2', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', '2026-11-11T19:14:13.4192620');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('C6D994B5-98EF-430C-99DC-6913052D2F34', '0ED981E5-123B-4BAF-98EC-73861E478440', 1, '9C470C02-30A8-4453-B95B-3E25DE23AC3E', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:15.3763120');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('78C704F8-3A41-4418-96DD-89389C6D400C', '0ED981E5-123B-4BAF-98EC-73861E478440', 2, '69D8F38C-2421-4C5B-ACBF-9851F2BBD033', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:15.4162540');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('8B9B9FA7-C1DE-47A4-840E-886F247C1088', '6E5FD2D0-F4D2-4346-AA54-8AE0E7AB8F76', 1, 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:14.4707610');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('59D6AF7A-92AF-4008-AF54-4EAFDBA74F07', '6E5FD2D0-F4D2-4346-AA54-8AE0E7AB8F76', 2, 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:14.5086820');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('04C16D08-A1E9-4DD7-9805-51FC27E76D18', '6E5FD2D0-F4D2-4346-AA54-8AE0E7AB8F76', 3, 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', '8343480F-F757-439B-904C-A3A5B89C0811', '2026-11-11T19:14:14.5515490');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('EE56F165-5813-4489-A45C-E67B63F4C9D1', '6E5FD2D0-F4D2-4346-AA54-8AE0E7AB8F76', 4, 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', '8343480F-F757-439B-904C-A3A5B89C0811', '2026-11-11T19:14:14.5992700');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('ADF128E4-2CC7-43EF-AC69-D3396D50C8CA', '6E5FD2D0-F4D2-4346-AA54-8AE0E7AB8F76', 5, 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', '2026-11-11T19:14:14.6486000');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('D2055842-9470-4A1F-A0F7-53E31679737C', '6E5FD2D0-F4D2-4346-AA54-8AE0E7AB8F76', 6, 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', '2026-11-11T19:14:14.6967890');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('92FE96E5-8573-4110-A0ED-EE90A3B3F356', '6E5FD2D0-F4D2-4346-AA54-8AE0E7AB8F76', 7, 'C27BFAD7-5D17-4CD8-9953-E2433E1F3D8B', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', '2026-11-11T19:14:14.7423300');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('E8B278BB-5C18-40FE-93F2-D2627D38960B', '6E5FD2D0-F4D2-4346-AA54-8AE0E7AB8F76', 8, 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', '2026-11-11T19:14:14.7968740');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('2C561925-F701-414E-B3D2-8E164080ABA0', '8968944E-6173-489E-A29F-9697B8FB44D2', 1, '0DEE8E96-09C1-4896-9991-50A4D5C4648F', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:14.9085110');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('B21C6C2F-3840-4BE4-9ED9-EC83878E0E8C', '8968944E-6173-489E-A29F-9697B8FB44D2', 2, '134C3D8D-EA9B-470F-826C-FFDADA07A5F2', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:14.9639160');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('91270199-06A3-48D0-87B2-AFACB3959213', 'E0FF304D-2EBD-4B24-9CF4-E862D6778F03', 1, 'BC665E69-5EAC-418E-8249-8D7CE4E10541', '8343480F-F757-439B-904C-A3A5B89C0811', '2026-11-11T19:14:15.7039410');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('35877DF8-C79E-43C2-A58F-45BC0AE5FACD', 'E0FF304D-2EBD-4B24-9CF4-E862D6778F03', 2, '3E1D2330-7FD4-4788-943F-00B564F1F064', '8343480F-F757-439B-904C-A3A5B89C0811', '2026-11-11T19:14:15.7532700');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('492A6F21-FC2A-49F2-A3F8-B62EA1552636', 'E0FF304D-2EBD-4B24-9CF4-E862D6778F03', 3, 'BC665E69-5EAC-418E-8249-8D7CE4E10541', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:15.8036900');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('0B9E8BED-AC36-4231-885D-85614ACB2D99', 'E0FF304D-2EBD-4B24-9CF4-E862D6778F03', 4, '3E1D2330-7FD4-4788-943F-00B564F1F064', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:15.8469990');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('20D2BF0F-0F93-4665-A4E2-0D1FC44DD6ED', 'E0FF304D-2EBD-4B24-9CF4-E862D6778F03', 5, 'BC665E69-5EAC-418E-8249-8D7CE4E10541', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', '2026-11-11T19:14:15.8903290');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('397A8A28-581B-4023-8B09-78B136A61757', 'E0FF304D-2EBD-4B24-9CF4-E862D6778F03', 6, '3E1D2330-7FD4-4788-943F-00B564F1F064', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', '2026-11-11T19:14:15.9322110');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('452E32D5-4223-4CA9-A526-861C37ECE656', 'E0FF304D-2EBD-4B24-9CF4-E862D6778F03', 7, 'BC665E69-5EAC-418E-8249-8D7CE4E10541', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', '2026-11-11T19:14:15.9763450');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('5F9F5D29-B44E-41E7-AC90-BC282778255F', 'E0FF304D-2EBD-4B24-9CF4-E862D6778F03', 8, '3E1D2330-7FD4-4788-943F-00B564F1F064', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', '2026-11-11T19:14:16.0187330');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('0EE8A79B-F013-4B21-A866-84C9C66BBE22', 'EB1B2AFD-BC0A-4DAE-BDDD-EA455FB21EF8', 1, 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', '8343480F-F757-439B-904C-A3A5B89C0811', '2026-11-11T19:14:12.6377130');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('17CFDAB2-00B7-46AC-97A6-6E4E6EBC043B', 'EB1B2AFD-BC0A-4DAE-BDDD-EA455FB21EF8', 2, '0DEE8E96-09C1-4896-9991-50A4D5C4648F', '8343480F-F757-439B-904C-A3A5B89C0811', '2026-11-11T19:14:12.7400970');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('DE6FF5BB-7C17-4A6A-A464-175C4F6A3790', 'EB1B2AFD-BC0A-4DAE-BDDD-EA455FB21EF8', 3, 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:12.7777360');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('2B35A8CE-9156-41C9-AAC5-E814405F6B27', 'EB1B2AFD-BC0A-4DAE-BDDD-EA455FB21EF8', 4, '0DEE8E96-09C1-4896-9991-50A4D5C4648F', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', '2026-11-11T19:14:12.8129470');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('ACA28F3F-035C-4537-8FC2-086C49D9D7A9', 'EB1B2AFD-BC0A-4DAE-BDDD-EA455FB21EF8', 5, 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', '2026-11-11T19:14:12.8641250');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('62A78D27-45DD-42B3-9026-02251CA8FC00', 'EB1B2AFD-BC0A-4DAE-BDDD-EA455FB21EF8', 6, '0DEE8E96-09C1-4896-9991-50A4D5C4648F', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', '2026-11-11T19:14:12.9308880');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('216999B6-FD2C-4408-A5CA-CEAAFD46FDFC', 'EB1B2AFD-BC0A-4DAE-BDDD-EA455FB21EF8', 7, 'FEE52FC8-50C0-4F1E-8B93-B5BE5ED7A07D', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', '2026-11-11T19:14:12.9669840');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('BED9C6F8-09F7-452D-9B23-AE9C90E9A76A', 'EB1B2AFD-BC0A-4DAE-BDDD-EA455FB21EF8', 8, '0DEE8E96-09C1-4896-9991-50A4D5C4648F', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', '2026-11-11T19:14:13.0051560');

-- AuditEntries (32)
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('F0C59491-07EA-4E96-A415-158561BC11AD', '2026-11-11T19:14:09.8821100', N'Skill', 'F344174B-B9BD-4B66-A3F6-222E852BCA5E', N'Skill created.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('26C5E977-9A11-48B0-9F4D-6C1CEB0980FF', '2026-11-11T19:14:09.9905550', N'Skill', '8343480F-F757-439B-904C-A3A5B89C0811', N'Skill created.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('187F825F-46A5-4F5A-9B58-30B609633B24', '2026-11-11T19:14:10.0157240', N'Skill', '3BA65AEF-ED9D-4C92-8728-3C1BA77042D0', N'Skill created.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('B12A3D71-7A59-4164-B368-F174FA308311', '2026-11-11T19:14:10.0401060', N'Skill', 'EA25E2F7-8CD3-4DD1-BB46-CD8A366F18FF', N'Skill created.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('1D358101-FB20-4088-902D-E3136873316F', '2026-11-11T19:14:10.0605110', N'Skill', '63437527-FEE9-4B27-ADB4-24A3BF892C1F', N'Skill created.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('7E0B06AA-4C70-455F-9CAB-602F3F616CA4', '2026-11-11T19:14:10.0921370', N'Skill', 'C785E164-5D2D-466C-91A1-4B2CF83F1504', N'Skill created.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('6F70CA01-91CE-45F9-AA7D-B9EFE5100AAF', '2026-11-11T19:14:10.1224910', N'Skill', '8DE19077-B9AF-4F94-8DB7-AFA70E458E71', N'Skill created.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('7E75934F-191F-4F87-8D9E-A05EBBBB5CC2', '2026-11-11T19:14:10.1711930', N'Skill', '8DE19077-B9AF-4F94-8DB7-AFA70E458E71', N'Skill updated and deactivated.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('0277BC17-A60F-4751-9809-F9486DF2D6AE', '2026-11-11T19:14:10.2121820', N'Skill', '63437527-FEE9-4B27-ADB4-24A3BF892C1F', N'Skill updated.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('DC5E2108-9AEC-4F0B-8CE0-77795AC388C4', '2026-11-11T19:14:10.2558870', N'Skill', '21FBE8AD-718E-4121-8173-07185D7449E2', N'Skill created by importer ''json''.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('4D8BDD08-BB0A-4AFA-9D16-426F57B71C7E', '2026-11-11T19:14:10.2709550', N'Skill', '4CA22634-41B3-43BC-9BA5-29F9CEC8A244', N'Skill created by importer ''json''.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('D11ABE49-DE5A-49DC-80D8-F3456CBF8473', '2026-11-11T19:14:10.3058090', N'Skill', '8A404C12-C3B3-4AD2-BC3E-A1B222F3D697', N'Skill created by importer ''xml''.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('AD39384D-73F7-4C62-ADA8-9CEC07640C1A', '2026-11-11T19:14:11.7514120', N'Tournament', '11C557BD-126E-4428-868B-AF6F4EC49D7E', N'Tournament created.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('26594752-3904-4D6D-86E4-A16CE871211E', '2026-11-11T19:14:12.3460400', N'Tournament', '11C557BD-126E-4428-868B-AF6F4EC49D7E', N'First round generated. Tournament started.', '51D336DF-1E18-4986-AF11-026624564782', N'valesuarez');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('57F86804-A383-42AF-94AC-5D2F8AEAAC16', '2026-11-11T19:14:13.7608860', N'Tournament', '11C557BD-126E-4428-868B-AF6F4EC49D7E', N'Tournament finished. Champion: mateog.', '51D336DF-1E18-4986-AF11-026624564782', N'valesuarez');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('F2538FDD-6C61-4679-B8FC-737458BBAE73', '2026-11-11T19:14:13.8037420', N'Tournament', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', N'Tournament created.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('620EA8EF-075F-4193-A805-412A68C6FE58', '2026-11-11T19:14:13.8533540', N'Tournament', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', N'Required skill ''RAYOSONICO'' added.', '51D336DF-1E18-4986-AF11-026624564782', N'valesuarez');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('28D18BBA-0C31-4FFD-AA2C-A01457DD2371', '2026-11-11T19:14:13.9653260', N'Tournament', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', N'Required skill ''PASOVELOZ'' added.', '51D336DF-1E18-4986-AF11-026624564782', N'valesuarez');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('5C99AD61-DE52-47B0-89BF-E0FA4093C513', '2026-11-11T19:14:13.9940290', N'Tournament', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', N'Required skill ''PASOVELOZ'' removed.', '51D336DF-1E18-4986-AF11-026624564782', N'valesuarez');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('47F8ED11-20E4-4861-B625-EC4E591B54F8', '2026-11-11T19:14:14.2929340', N'Tournament', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', N'First round generated. Tournament started.', '51D336DF-1E18-4986-AF11-026624564782', N'valesuarez');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('8D9A62BE-2918-477D-8F3E-6787B30A7034', '2026-11-11T19:14:14.3371170', N'Tournament', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', N'Tournament suspended. Reason: Mantenimiento del servidor de batallas durante la noche.', '51D336DF-1E18-4986-AF11-026624564782', N'valesuarez');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('26B641B5-6959-4456-85BF-9C200E39A442', '2026-11-11T19:14:14.3617020', N'Tournament', 'BA5DA2A6-7155-4B3D-AE42-32E134E20788', N'Tournament resumed.', '51D336DF-1E18-4986-AF11-026624564782', N'valesuarez');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('305EC652-658B-4818-8F41-5211D536E1BF', '2026-11-11T19:14:15.4564900', N'Tournament', 'CFC4B2ED-0560-444E-940C-5F526F474480', N'Tournament created.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('ED742E59-05C3-40E3-8587-2BDAF64BFA04', '2026-11-11T19:14:15.4872060', N'Tournament', 'CFC4B2ED-0560-444E-940C-5F526F474480', N'Required skill ''FUEGOAURA'' added.', '88FBDB78-9ADF-4B46-9FA1-90AF42ABCD06', N'martintech');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('5711640E-A85C-4E80-A6C9-51A62F0CD7AD', '2026-11-11T19:14:15.6286050', N'Tournament', 'CFC4B2ED-0560-444E-940C-5F526F474480', N'First round generated. Tournament started.', '88FBDB78-9ADF-4B46-9FA1-90AF42ABCD06', N'martintech');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('28A1EF92-D94E-4F3E-8EEE-822AF487CA19', '2026-11-11T19:14:16.4144220', N'Tournament', 'CFC4B2ED-0560-444E-940C-5F526F474480', N'Tournament suspended. Reason: Un jugador reporto problemas de conexion; se revisa antes de continuar.', '88FBDB78-9ADF-4B46-9FA1-90AF42ABCD06', N'martintech');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('4A26CD9D-A1E6-460B-BAE9-A385B3CB15B0', '2026-11-11T19:14:16.4509810', N'Tournament', '46413CC2-C905-427F-87EA-B4AB4070B94E', N'Tournament created.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('2870FED6-0A70-4CC7-A5B2-B57F1CAB5993', '2026-11-11T19:14:16.5806140', N'Tournament', '46413CC2-C905-427F-87EA-B4AB4070B94E', N'Tournament cancelled.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('D6255951-0018-4272-9CBB-D1B8E60B0354', '2026-11-11T19:14:16.6094360', N'Tournament', '1B700901-311D-49C8-B6E9-C155DCE1E649', N'Tournament created.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('93784575-FB1C-4192-8C90-2F46A9958600', '2026-11-11T19:14:16.6449230', N'Tournament', '1B700901-311D-49C8-B6E9-C155DCE1E649', N'Tournament updated and its Elo rule changed.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('24C65B0A-9D56-4547-B689-CA88640495DA', '2026-11-11T19:14:16.6795070', N'Tournament', '1B700901-311D-49C8-B6E9-C155DCE1E649', N'Required skill ''FUEGOAURA'' added.', '51D336DF-1E18-4986-AF11-026624564782', N'valesuarez');
INSERT INTO [AuditEntries] ([Id], [OccurredAt], [Entity], [EntityId], [Description], [UserId], [UserNickname]) VALUES ('EA8B5FF2-CFC9-4BA2-AEA0-2D63778FD505', '2026-11-11T19:14:16.9041080', N'Tournament', '58CA1640-37D0-48F5-A2D0-FDD86ACAEAB1', N'Tournament created.', 'E861D0DC-E5D5-415D-9703-1033B55EB3C5', N'admin');

COMMIT TRANSACTION;
END;
GO
