-- Data from the exercise spreadsheet: db/Practical Exercise Data - Applications Developer B6.xlsx
-- Idempotent: safe to run more than once. Run AFTER the migrations have created the tables.
-- Passwords are bcrypt hashes; the plaintext values are not stored anywhere in this repo.
SET NOCOUNT ON;
GO

-- Locations: stage the flat spreadsheet rows, then fan out into the 3 normalised tables
DECLARE @Stage TABLE (Region nvarchar(100), Site nvarchar(150), Building nvarchar(150));
INSERT INTO @Stage VALUES
    (N'Staffordshire', N'Stafford Community Health Hub', N'Alder House'),
    (N'Staffordshire', N'Stafford Community Health Hub', N'Birch House'),
    (N'Staffordshire', N'Cannock Wellbeing Campus', N'Cedar House'),
    (N'Staffordshire', N'Cannock Wellbeing Campus', N'Hawthorn House'),
    (N'Shropshire', N'Shrewsbury Integrated Care Centre', N'Rowan House'),
    (N'Shropshire', N'Shrewsbury Integrated Care Centre', N'Willow House'),
    (N'Shropshire', N'Oswestry Community Clinic', N'Sycamore House'),
    (N'Shropshire', N'Oswestry Community Clinic', N'Beech House'),
    (N'West Midlands', N'Birmingham South Health Centre', N'Chestnut House'),
    (N'West Midlands', N'Birmingham South Health Centre', N'Linden House'),
    (N'West Midlands', N'Dudley Community Hospital Site', N'Maple House'),
    (N'West Midlands', N'Dudley Community Hospital Site', N'Oak House'),
    (N'Worcestershire', N'Worcester Riverside Clinic', N'Ash House'),
    (N'Worcestershire', N'Worcester Riverside Clinic', N'Elm House'),
    (N'Worcestershire', N'Redditch Health & Wellbeing Centre', N'Juniper House'),
    (N'Worcestershire', N'Redditch Health & Wellbeing Centre', N'Yew House'),
    (N'Warwickshire', N'Nuneaton Wellbeing Hub', N'Hazel House'),
    (N'Warwickshire', N'Nuneaton Wellbeing Hub', N'Ivy House'),
    (N'Warwickshire', N'Leamington Spa Community Clinic', N'Heather House'),
    (N'Warwickshire', N'Leamington Spa Community Clinic', N'Bracken House'),
    (N'Derbyshire', N'Derby City Health Hub', N'Fern House'),
    (N'Derbyshire', N'Derby City Health Hub', N'Meadow House'),
    (N'Derbyshire', N'Chesterfield Community Clinic', N'Brook House'),
    (N'Derbyshire', N'Chesterfield Community Clinic', N'Riverside House'),
    (N'Nottinghamshire', N'Nottingham North Community Centre', N'Hilltop House'),
    (N'Nottinghamshire', N'Nottingham North Community Centre', N'Parkview House'),
    (N'Nottinghamshire', N'Mansfield Health Hub', N'Orchard House'),
    (N'Nottinghamshire', N'Mansfield Health Hub', N'Rosewood House'),
    (N'Leicestershire', N'Leicester Central Clinic', N'Stonebridge House'),
    (N'Leicestershire', N'Leicester Central Clinic', N'Kingsgate House'),
    (N'Leicestershire', N'Loughborough Health Campus', N'Queensgate House'),
    (N'Leicestershire', N'Loughborough Health Campus', N'Regent House'),
    (N'Northamptonshire', N'Northampton East Clinic', N'Victoria House'),
    (N'Northamptonshire', N'Northampton East Clinic', N'Churchill House'),
    (N'Northamptonshire', N'Kettering Community Health Hub', N'Cavendish House'),
    (N'Northamptonshire', N'Kettering Community Health Hub', N'Lichfield House'),
    (N'Lincolnshire', N'Lincoln City Clinic', N'Tamworth House'),
    (N'Lincolnshire', N'Lincoln City Clinic', N'Trent House'),
    (N'Lincolnshire', N'Boston Community Health Centre', N'Severn House'),
    (N'Lincolnshire', N'Boston Community Health Centre', N'Avon House'),
    (N'Herefordshire', N'Hereford Community Clinic', N'Meridian House'),
    (N'Herefordshire', N'Hereford Community Clinic', N'Northgate House'),
    (N'Herefordshire', N'Ross-on-Wye Health Hub', N'Southgate House'),
    (N'Herefordshire', N'Ross-on-Wye Health Hub', N'Westfield House');

INSERT INTO dbo.Regions (Name)
SELECT DISTINCT s.Region FROM @Stage s
WHERE NOT EXISTS (SELECT 1 FROM dbo.Regions r WHERE r.Name = s.Region);

INSERT INTO dbo.Sites (RegionId, Name)
SELECT DISTINCT r.RegionId, s.Site FROM @Stage s
JOIN dbo.Regions r ON r.Name = s.Region
WHERE NOT EXISTS (SELECT 1 FROM dbo.Sites x WHERE x.RegionId = r.RegionId AND x.Name = s.Site);

INSERT INTO dbo.Buildings (SiteId, Name)
SELECT DISTINCT si.SiteId, s.Building FROM @Stage s
JOIN dbo.Regions r  ON r.Name = s.Region
JOIN dbo.Sites   si ON si.RegionId = r.RegionId AND si.Name = s.Site
WHERE NOT EXISTS (SELECT 1 FROM dbo.Buildings b WHERE b.SiteId = si.SiteId AND b.Name = s.Building);
GO

-- Users (passwords are bcrypt hashes of the spreadsheet values; plaintext is not stored)
INSERT INTO dbo.Users (Name, Email, PasswordHash, RoleId, IsActive)
SELECT v.Name, v.Email, v.PasswordHash, v.RoleId, 1
FROM (VALUES
    (N'Pat Jones', N'pat.jones@example.nhs.uk', '$2b$12$2nQA43LMBU3m8wEsXC0U0.WVeTLOU1HDJWRO1x.ZdPQ/wqR9CUjhS', 1),
    (N'Aman Singh', N'aman.singh@example.nhs.uk', '$2b$12$zU1rBrjxuuVv5zVQlD0sneJwmdvxuKX061Hbz8ckZb3KcUvn8lttq', 1),
    (N'Sam Taylor', N'sam.taylor@example.nhs.uk', '$2b$12$BPffJYDKnwmq55YRZRZySOd74oC1/..LW4V7bAGRxUaCR.2ZmpwbS', 1),
    (N'Jordan Brown', N'jordan.brown@example.nhs.uk', '$2b$12$3OHpEieAQTne6qBg5EvzResdAq8m3zOZshnE8sN2Xd5ZOiqqslY8u', 1),
    (N'Riley Green', N'riley.green@example.nhs.uk', '$2b$12$NB9vkRxpbilP2exGKX/CtehDeXLi1yL1pko554h2Hsz6EMnQ8B33S', 2),
    (N'Alex Evans', N'alex.evans@example.nhs.uk', '$2b$12$0WTo2t8qbUvnI/CCRLWsEuf4u0f9j15R1aq.LxZHZ2.jyuTVuGwRu', 2),
    (N'Morgan Wood', N'morgan.wood@example.nhs.uk', '$2b$12$qHAyV5kuD1quDn1RILpeB.2s63iYQlVGSfq7/lgxBRduW4YbNdKqS', 2),
    (N'Sara Khan', N'sara.khan@example.nhs.uk', '$2b$12$XH0CsTrdWoWXYHhKG/NDQeHzFlY8ocrLPiSNerOdLDFDRefIQrQ4u', 2),
    (N'Jamie Clarke', N'jamie.clarke@example.nhs.uk', '$2b$12$AfE0OpKaxvUwDtC9cg9CwetWmpBvsvM9fuuHKSU5kdaD8/uO.Jope', 2),
    (N'Lee Wilson', N'lee.wilson@example.nhs.uk', '$2b$12$oJZxb2GO8Uyp7FSaoTQJJuvzf2zT7xqAc5dX/b2661/wstQftLQDK', 2),
    (N'Casey Hughes', N'casey.hughes@example.nhs.uk', '$2b$12$UrXNVjpAg2apwePx2IqTWeg6vaAtrF2fTm771nKyOFNVTiuEln3ly', 2),
    (N'Taylor Patel', N'taylor.patel@example.nhs.uk', '$2b$12$tG3YHT5rZh1VRKAMoPnu1.vBMSdn76XQCSz9xn9jSrVStsoVcezyq', 2),
    (N'Drew Cooper', N'drew.cooper@example.nhs.uk', '$2b$12$kKQOUk2/5KlHIklp5iOkpOKNfURV31uKjksvAuBBqUj0D0HRFoZNS', 2),
    (N'Kai Morris', N'kai.morris@example.nhs.uk', '$2b$12$dbKzytz8DWDqszF660a.juWgrrSFTvhpsrJa/JeNlZ8O4kiAWPhEi', 2)
) v(Name, Email, PasswordHash, RoleId)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Users u WHERE u.Email = v.Email);
GO
