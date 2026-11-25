-- An existing database the app doesn't own the schema of (database-first).
-- Entities and the DbContext are scaffolded from it by ../scaffold.ps1.

CREATE TABLE Courses (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    Name          TEXT    NOT NULL UNIQUE,
    DurationWeeks INTEGER NOT NULL
);

CREATE TABLE Packages (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    Name        TEXT NOT NULL UNIQUE,
    Description TEXT NULL
);

CREATE TABLE PackageCourses (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    PackageId INTEGER NOT NULL REFERENCES Packages (Id) ON DELETE RESTRICT,
    CourseId  INTEGER NOT NULL REFERENCES Courses (Id) ON DELETE RESTRICT,
    Seats     INTEGER NOT NULL,
    UNIQUE (PackageId, CourseId)
);
