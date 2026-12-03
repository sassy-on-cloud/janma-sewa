# Janma Sewa — Viva Questions and Answers

These short answers describe the educational demo, not a real government service.

1. **What is E-Governance?**  
   E-Governance is the use of digital technology to provide or support government information and services.

2. **What problem does Janma Sewa demonstrate?**  
   It demonstrates how an online application and status-tracking workflow could reduce uncertainty in a paper-based service journey.

3. **Is Janma Sewa an official government service?**  
   No. It is a college project using fictional records and is not connected to a municipality.

4. **What is ASP.NET Core MVC?**  
   It is a web framework that organizes an application into Models, Views, and Controllers.

5. **What does MVC stand for?**  
   Model-View-Controller.

6. **What is a Model?**  
   A model represents application data and, in this project, includes entities such as `BirthApplication` and `Certificate`.

7. **What is a Controller?**  
   A controller receives a web request, applies application logic, and returns a view or other response.

8. **What is a Razor View?**  
   A Razor view is a server-rendered template that combines HTML with C# expressions and tag helpers.

9. **Why use Razor instead of a separate React application?**  
   Razor keeps this educational project in one ASP.NET Core MVC application and avoids a separate frontend/API deployment.

10. **What is Entity Framework Core?**  
    EF Core is an object-relational mapper that lets C# code query and update a relational database.

11. **What is SQLite?**  
    SQLite is a lightweight relational database stored in a local file, useful for local development and demonstrations.

12. **How is the database connected?**  
    `Program.cs` registers `ApplicationDbContext` with EF Core’s SQLite provider and reads its connection string from configuration.

13. **What is a primary key?**  
    A primary key uniquely identifies a row in a database table.

14. **What is a foreign key?**  
    A foreign key stores a reference to a related row and helps represent relationships between tables.

15. **Give an example of a foreign key in this system.**  
    `BirthApplication.CitizenId` references the Identity user who owns the application.

16. **What is CRUD?**  
    CRUD means Create, Read, Update, and Delete—the basic operations performed on data.

17. **What is a database migration?**  
    A migration is a versioned set of schema changes that EF Core can apply to a database.

18. **Why are migrations useful?**  
    They make schema changes repeatable and allow the database structure to evolve with the application.

19. **What is ASP.NET Core Identity?**  
    Identity is the framework used for account management, password hashing, sign-in cookies, lockout, and role membership.

20. **How are passwords stored?**  
    ASP.NET Core Identity stores password hashes; the application does not implement its own password-hashing algorithm.

21. **What is authentication?**  
    Authentication determines which user has signed in.

22. **What is authorization?**  
    Authorization checks whether the signed-in user is permitted to perform an action.

23. **What roles are used?**  
    Citizen, WardOfficial, and Administrator.

24. **Why is hiding a button not enough to secure an action?**  
    A user can still send a request directly, so the controller must enforce authorization on the server.

25. **How does the app protect a citizen’s application?**  
    It associates each application with the signed-in Identity user and scopes citizen queries and detail actions by that owner.

26. **What is an IDOR vulnerability?**  
    Insecure Direct Object Reference is an access-control flaw where changing an object ID can reveal another user’s data.

27. **How did the demo test cross-user application access?**  
    A second citizen requested the first citizen’s application detail URL and received HTTP 404.

28. **How are uploaded files handled?**  
    The server checks supported extensions, file signatures, and size limits, then stores files under randomized names outside `wwwroot`.

29. **Why store uploads outside `wwwroot`?**  
    Files under `wwwroot` can be served as static public assets; private storage requires an authorized controller action.

30. **What is server-side validation?**  
    It is input checking performed on the server, so it remains effective even if client-side checks are bypassed.

31. **What is an antiforgery token?**  
    It is a token used to help prevent cross-site request forgery on state-changing web requests.

32. **What application statuses are modeled?**  
    Draft, Submitted, UnderReview, CorrectionRequired, Approved, and Rejected.

33. **Why keep a status-history table?**  
    It records who changed the workflow status, when it changed, and any associated note.

34. **How are correction requests validated?**  
    The WardOfficial workflow requires a reason before changing an application to CorrectionRequired.

35. **What happens after a citizen resubmits corrections?**  
    The application returns to UnderReview and the resubmission is added to its status history.

36. **When can a certificate be issued?**  
    Only when the application is Approved, and the system prevents a second certificate for the same application.

37. **What is QuestPDF used for?**  
    QuestPDF generates the educational PDF certificate.

38. **What is QRCoder used for?**  
    QRCoder generates a QR code that points to the certificate verification page.

39. **What information is encoded in the QR code?**  
    A verification URL and certificate number, not citizenship numbers or private documents.

40. **What does public certificate verification show?**  
    A limited result with certificate number, the child’s first name, registration date, municipality/ward, and valid/revoked status.

41. **What do “valid” and “revoked” mean in this project?**  
    They describe a record’s state in the local demo database, not legal validity.

42. **How does an Administrator differ from a WardOfficial?**  
    Administrators manage roles and overall system administration; WardOfficials process applications assigned to their municipality and ward.

43. **How does the project display database statistics?**  
    Dashboard controllers query SQLite and pass calculated values to Razor views.

44. **Why use view models?**  
    View models carry only the data needed by a particular page or form, rather than coupling every view directly to a database entity.

45. **Does the project send password-reset emails?**  
    No. An email sender is not configured, so the password-reset page explains the limitation.

46. **What is the current testing limitation?**  
    There is no dedicated automated test project; the reported checks used browser workflows, HTTP responses, SQLite inspection, and build commands.

47. **What is the most important security boundary?**  
    Server-side authorization and ownership checks in controllers and database queries.

48. **What could be added in the future?**  
    Automated tests, email delivery, accessibility/localization work, stronger operations, and authorized integration with official systems.
