UPDATE Users
SET PasswordHash = '$2a$12$NzZz1xKN8MeOn9qBBmAh8.zKHQHUsCFlOrumsSq1NSeZBMdMnhYge'
WHERE LOWER(Email)='admin@autoline.com';
SELECT LEN(PasswordHash) AS Length, PasswordHash FROM Users WHERE LOWER(Email)='admin@autoline.com';
