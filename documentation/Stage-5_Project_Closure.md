# Zumrah — Stage 5: Project Closure

**Project:** Zumrah (زمرة)  
**Date:** December 1, 2026  
**Target audience:** King Saud University (KSU) students, starting with the College of Computer and Information Sciences  
**Repository:** [brdga4/Zumrah](https://github.com/brdga4/Zumrah)  
**Application:** [zumrah.tech](https://zumrah.tech)

## 1. Executive Summary

Zumrah is a university community platform that brings academic conversations, course communities, and study materials into one organized environment. It addresses the difficulties students face when communication and resources are scattered across WhatsApp groups, Telegram channels, and external file-sharing links.

Throughout the five portfolio project stages, we progressed from idea selection and planning to technical design, development, integration, deployment, and project closure. The resulting MVP consists of a Student Portal, an Admin Portal, and a shared ASP.NET Core backend supporting academic management, real-time messaging, file sharing, and moderation.

The project delivered the core academic and moderation workflows while adapting the original authentication strategy to university restrictions. It also provided practical experience in software architecture, cloud deployment, quality assurance, project management, and team collaboration.

## 2. Team and Responsibilities

| Team member | Role | Main contributions |
|---|---|---|
| Basem Tashkandi | Project Manager & Backend Developer | Project planning, architecture, technical documentation, student APIs, authentication, enrollment, SignalR, file storage, cloud infrastructure, integration, and presentation preparation. |
| Mohammed Aldawsari | Backend Developer | Admin APIs, academic management, course unassignment, authorization, database and cloud storage verification, backend QA, and test documentation. |
| Ahmed Alshahrani | Frontend Developer | React frontend development, responsive interfaces, reusable components, API and SignalR integration, Figma, and user experience. |
| Ali Sayah | Frontend Developer | Student and admin interface improvements, shared components, academic management, course assignment and unassignment, file/report review, and frontend verification. |

## 3. Project Lifecycle

| Stage | Activities and outcomes |
|---|---|
| **1 — Team Formation & Idea Development** | Evaluated an AI course-material assistant, an entertainment booking platform, and Zumrah. Selected Zumrah based on student needs, feasibility, cost, and scope. |
| **2 — Project Charter Development** | Defined objectives, stakeholders, MVP scope, team responsibilities, risks, and development milestones. |
| **3 — Technical Documentation** | Produced user stories, UI mockups, architecture, database and class diagrams, sequence diagrams, API contracts, technical justifications, and SCM/QA strategies. |
| **4 — MVP Development** | Implemented both portals and the backend, integrated database, messaging, storage, and email services, configured deployment, resolved technical issues, and performed testing. |
| **5 — Project Closure** | Evaluated project outcomes, prepared the final presentation, conducted the team retrospective on December 1, 2026, and documented lessons learned and future recommendations. |


## 4. Results Summary

### 4.1 Student Portal

- Register using a university email and password, verify email ownership using an OTP, and sign in.
- Select a college and major, and view or update profile information.
- Browse courses available to the student's major, join or leave course communities, and view enrolled courses.
- Participate in major and course chat rooms, retrieve message history, and exchange messages in real time through SignalR.
- Upload PDF study materials for review, and access and download approved materials for joined courses.
- Report inappropriate messages for administrator review.

Course enrollment in Zumrah refers to joining a course community, not official university course registration.

### 4.2 Admin Portal

- Administrator login.
- Create and update colleges, majors, and courses.
- Assign and unassign courses to majors without deleting the underlying courses.
- Review, download, approve, or reject uploaded course materials.
- Review reported messages, dismiss reports, and remove messages that violate community rules.

### 4.3 Comparison with Original Objectives

The following comparison focuses on the core functional objectives in the [Stage 2 Project Charter](Stage-2_Project_Charter_Development.md).

| Original objective | Final outcome | Status |
|---|---|---|
| University authentication using Microsoft OAuth | University email and password authentication with OTP verification during registration. | Objective retained; implementation changed |
| Self-service course enrollment based on major | Course availability, enrollment, withdrawal, and enrolled-course lists. | Implemented |
| Real-time course communication using SignalR | Major and course chat rooms, live messaging, and stored message history. | Implemented |
| Centralized study materials | PDF upload, cloud storage, review, approval, and authorized download. | Implemented |
| Academic management through an Admin Portal | College, major, and course management, including course assignment and unassignment. | Implemented; unassignment added during development |
| File review and chat moderation | File approval/rejection, report review, dismissal, and message removal. | Implemented |

Microsoft OAuth was replaced because external applications using university Microsoft accounts require approval from the university's IT department. Email verification preserves the objective of verifying university email ownership without relying on that approval.


## 5. Technical Showcase and Development Process

### 5.1 System Architecture

```mermaid
flowchart TD
    S[Student Portal - React / Vite] <-->|REST API and SignalR| B[ASP.NET Core Backend]
    A[Admin Portal - React / Vite] <-->|REST API| B
    B <-->|EF Core| DB[(MySQL)]
    B <-->|PDF upload and download| AZ[Azure Blob Storage]
    B -->|Registration OTP email| R[Resend]
```

| Technology | Purpose |
|---|---|
| React, JavaScript, Vite, CSS | Responsive student and administrator interfaces with reusable components. |
| C#, .NET, ASP.NET Core Minimal APIs | Backend endpoints, business logic, authentication, and authorization. |
| Entity Framework Core and MySQL | Relational data, relationships, migrations, queries, and integrity constraints. |
| SignalR | Live message delivery; REST APIs retrieve stored message history. |
| JWT | Authenticated identity and roles, alongside backend resource authorization checks. |
| Azure Blob Storage | PDF storage, separate from file metadata and review status in MySQL. |
| Resend | Delivery of email verification codes generated and verified by the backend. |
| Azure App Service, Azure MySQL, Cloudflare Pages | Backend, database, and frontend hosting. |


### 5.2 API Implementation

The reviewed implementation registers **33 REST endpoints**, plus the SignalR hub at `/hubs/chat`. Representative endpoints are shown below (route constraints omitted for readability).

| Method | Endpoint | Purpose |
|---|---|---|
| `POST` | `/api/auth/student/register` | Initiate student registration. |
| `POST` | `/api/auth/student/verify-email` | Complete email verification. |
| `POST` | `/api/enrollments` | Join a course community. |
| `DELETE` | `/api/enrollments/{courseId}` | Leave a course community. |
| `GET` | `/api/chat-rooms/{chatRoomId}/messages` | Retrieve chat history. |
| `POST` | `/api/courses/{courseId}/files` | Upload course material. |
| `PATCH` | `/api/admin/files/{fileId}` | Approve or reject material. |
| `DELETE` | `/api/admin/majors/{majorId}/courses/{courseId}` | Unassign a course from a major. |
| `PATCH` | `/api/admin/reports/{reportId}` | Review a message report. |



### 5.3 Development Workflow

- **GitHub Projects:** Task management and progress tracking.
- **Git & GitHub:** Simplified Gitflow branching strategy, with short-lived `feature/*`, `fix/*`, and `docs/*` branches integrated into `development` through Pull Requests before release to `main`.
- **Conventional Commits:** Prefixes such as `feat:`, `fix:`, `docs:`, and `test:`.
- **GitHub Actions:** Automated backend build and frontend build/lint checks on pushes and Pull Requests targeting the integration and release branches.
- **Technical documentation:** Shared API contracts to support parallel frontend and backend development.

## 6. Quality Assurance and Project Metrics

### 6.1 Testing Performed

| Method | Tools | Coverage |
|---|---|---|
| Frontend unit tests | Vitest | Login email/identifier and password validation in both portals. |
| Backend unit tests | xUnit | JWT identity, role, expiration, signature, and OTP generation and verification. |
| API testing | Postman, curl | Extensive manual API testing using curl, alongside Postman, covering authentication, protected routes, profiles, course availability, enrollment, duplicate prevention, and withdrawal. |
| Database verification | MySQL, Docker | Duplicate enrollment prevention and enrollment deletion. |
| Cloud integration testing | Azure Blob Storage, MySQL, API requests | PDF upload, listing, approval, access, and download. |
| User testing | Hands-on application use and direct feedback | Students and other participants tried the application and provided feedback on their experience. |
| Automated CI checks | GitHub Actions | Backend build and both frontend build/lint checks. |


### 6.2 Measurable Results

| Metric | Result |
|---|---:|
| Web applications | 2 |
| Implemented REST endpoints | 33 |
| Backend xUnit tests passed in recorded run | 9/9 |
| Successful Postman QA request scenarios | 12 |
| Frontend Vitest test cases defined | 16 (8 per portal) |

The 12 Postman scenarios include successful requests and expected error responses, such as `401 Unauthorized` for invalid or missing credentials and `409 Conflict` for duplicate enrollment.

We demonstrated Zumrah to students and other people, invited them to use the application, and collected their qualitative feedback. No quantitative user satisfaction, load-testing, latency, or overall code coverage measurements were available. The reported results therefore describe specific verified scenarios, not exhaustive system coverage or an independent retest of the deployed application.

### 6.3 QA Evidence

- [Backend QA evidence](../qa/backend-qa-evidence/)
- [Postman collection](../qa/backend-qa-evidence/Postman/Zumrah-Backend-MVP-QA.postman_collection.json) and [results](../qa/backend-qa-evidence/Postman/)
- [Nine passing xUnit tests](../qa/backend-qa-evidence/xUnit/All-xUnit-9-Passed.png) and [backend test project](../backend/Zumrah.Api.Tests/)
- [MySQL enrollment evidence](../qa/backend-qa-evidence/MySQL/)
- [Azure storage and file review evidence](../qa/backend-qa-evidence/Azure/)
- [Frontend source and tests](../frontend/)
- [GitHub Actions CI configuration](../.github/workflows/ci.yaml)

## 7. Challenges and Lessons Learned

| Challenge | Response | Lesson learned |
|---|---|---|
| University Microsoft authentication restrictions | Implemented email/password authentication with OTP verification. | Validate external dependencies and approval requirements early. |
| Learning unfamiliar frameworks during development | Studied ASP.NET Core, EF Core, React, and SignalR while implementing features. | Strengthen technical fundamentals before development and reserve time for learning. |
| Database relationships and access control | Modeled academic relationships and enrollment, implemented backend permission checks, and verified database behavior. | Authentication and authorization are separate; data integrity and resource permissions must be enforced by the backend. |
| Frontend/backend integration and real-time messaging | Used API contracts, team coordination, and SignalR alongside REST APIs and persistent storage. | Integrate complete workflows earlier and account for permissions, synchronization, and connection changes. |
| Cloud deployment and configuration | Investigated CORS, environment variables, dependency issues, deployment targets, and storage connectivity. | Local build success does not guarantee correct production behavior. |
| Shared UI and design consistency | Reused components while preserving existing behavior and checking both portals. | When modifying shared components, preserve their existing behavior and test both portals in the browser to prevent unintended changes. |
| Parallel development | Assigned responsibilities, tracked tasks in GitHub Projects, and integrated changes through Pull Requests. | Identify dependencies early, delegate effectively, and measure progress through integrated features. |
| Software quality | Used unit tests, API tests, database checks, cloud integration testing, and manual verification. | Test unsuccessful scenarios and security boundaries, not only successful requests and builds. |

## 8. Team Retrospective

### 8.1 What Went Well

- We selected a clear student problem and maintained a focused MVP objective.
- Dividing frontend and backend responsibilities enabled parallel development.
- Technical documentation and GitHub Projects provided shared references for coordination.
- Gitflow and Pull Requests helped organize contributions and integration.
- The team adapted to the authentication restriction rather than abandoning verified university access.

### 8.2 Individual Reflections

#### Basem — Project Manager & Backend Developer

Basem managed the project while learning and developing the backend using C#, ASP.NET Core, and Entity Framework Core. One of his biggest challenges was learning these technologies while being responsible for planning the project, distributing tasks, designing the system, and making technical decisions. He worked on student authentication, database design, course enrollment, real-time messaging using SignalR, file storage, and cloud deployment.

Throughout the project, he faced several challenges, such as replacing Microsoft OAuth with email verification, managing student permissions, resolving dependency and CORS issues, and connecting the frontend and backend. He also spent a significant amount of time manually testing APIs using curl. These experiences taught him the importance of understanding why code works rather than simply getting it to work. As a Project Manager, he also learned that assigning tasks is not enough; he needs to understand how tasks depend on each other, communicate changes clearly, and help team members when they face difficulties.

For future projects, Basem would spend more time learning the required technologies before development, investigate external service limitations earlier, and integrate and test features throughout development rather than leaving much of the testing until the end. He would also improve his understanding of frontend development and better balance his responsibilities as a developer and Project Manager.

#### Mohammed — Backend Developer

Mohammed worked mainly on the Admin Backend using C# and ASP.NET Core, developing APIs for managing colleges, majors, and courses. He also worked on authentication, authorization, database operations, and backend testing. His main challenges included configuring the development environment, connecting to MySQL, resolving API route conflicts, and working with Azure Blob Storage.

A major part of his experience was learning how to properly test backend functionality. He completed 12 Postman test scenarios, verified nine passing xUnit tests, and used MySQL to check whether API requests produced the expected database changes. He also used Docker to set up an isolated testing database and verified the file approval and download process. This taught him that an application running successfully does not necessarily mean it is working correctly. Testing invalid requests, checking user permissions, and verifying database changes are just as important as testing successful operations.

For future projects, Mohammed would focus on improving his knowledge of backend development, database design, security, and software architecture. He would also spend more time writing automated tests, identifying problems earlier, and documenting test results so that other team members can understand and reproduce them.

#### Ahmed — Frontend Developer

Ahmed worked on developing the frontend using JavaScript, React, Vite, and CSS. During the project, he learned how to build responsive interfaces, create reusable components, connect the frontend to backend APIs, and work with SignalR. He also gained experience using Figma, Git, GitHub, and GitHub Projects while working alongside the other developers.

One of his biggest challenges was learning React while developing an actual application and working within project deadlines. He also faced difficulties maintaining a consistent design across different pages and integrating frontend features with the backend. Through this experience, he learned that frontend development is not only about making an application look good, but also about making it easy to use, understanding users' needs, and ensuring that features work correctly.

For future projects, Ahmed would strengthen his JavaScript and React fundamentals before starting development and create a shared component system earlier to reduce repeated code and maintain a consistent design. He would also consider using TanStack Query to simplify API integration and shadcn/ui to speed up interface development. Additionally, he would focus more on testing and code quality from the beginning.

#### Ali — Frontend Developer

Ali contributed to both the Student Portal and Admin Portal, particularly the interfaces for managing colleges, majors, courses, uploaded files, and reported messages. He also worked on reusing existing React components between the two portals to reduce repeated code and maintain a consistent design.

One of his main challenges was modifying shared components without breaking existing student functionality. He learned that a change made for the Admin Portal could unintentionally affect navigation, buttons, or other behavior in the Student Portal. He also learned the importance of understanding backend endpoints before connecting them to the interface. For example, removing a course from a major is different from deleting the course entirely, and the interface needs to reflect that difference correctly.

Working with multiple developers also helped Ali improve his understanding of Git branches, rebasing, merge conflicts, and Pull Requests. He learned to review his changes carefully and verify both applications before pushing updates. He also realized that passing lint and build checks does not replace opening the application in the browser and testing its actual behavior.

For future projects, Ali would focus on clarifying requirements before making changes, establishing shared components earlier, and testing both applications whenever shared code is modified. He would also continue improving his understanding of React, API integration, and Git to make collaboration easier and reduce unintended problems.

### 8.3 Improvements for Future Projects

| Area | Recommended action |
|---|---|
| Technical preparation | Validate high-risk dependencies and develop small proofs of concept before full implementation. |
| Integration | Organize shorter milestones around complete user workflows and hold regular integration reviews. |
| Frontend consistency | Establish shared components and asset conventions early; verify both portals after shared changes. |
| Testing | Define acceptance tests from the beginning, run unit tests in CI, expand browser and integration tests, and collect user feedback. |
| Team coordination | Communicate blockers and dependencies early, and reserve time for reviews. |

## 9. Future Recommendations

- **Quality and security:** Expand automated tests, verify authorization and real-time reconnection scenarios, align frontend and backend email validation, and introduce performance testing and monitoring.
- **User experience:** Continue collecting student feedback and improve accessibility, responsiveness, navigation, and data loading.
- **Academic expansion:** Support more colleges and majors within KSU and evaluate expansion to other universities.
- **Maintainability:** Keep API documentation, configuration, architecture, and shared components aligned with implementation.

## 10. Presentation and MVP Demonstration

- [Final Zumrah presentation (PDF)](docs/Zumrah_Presentation.pdf) — 15 slides covering the project journey, technical implementation, results, lessons learned, and live MVP demo.
- [MVP demo (MP4)](docs/demo.mp4) — reserved link for the 2–3 minute walkthrough of student and administrator features.
- **YouTube demo:** ` `


## 11. Conclusion

Zumrah transformed a recognizable university student problem into a functional academic community MVP with student and administrator workflows, real-time communication, file sharing, and moderation. The team adapted to external constraints, integrated multiple technologies, and collected evidence of key QA outcomes.

Our most important lesson is that successful software engineering depends on planning, communication, collaboration, early integration, and continuous testing as much as it depends on programming. The project provided a foundation for further technical and professional growth, as well as future development of Zumrah.

## 12. References

- [Stage 1 — Team Formation and Idea Development](Stage-1_Team_Formation_and_Idea_Development.md)
- [Stage 2 — Project Charter Development](Stage-2_Project_Charter_Development.md)
- [Stage 3 — Technical Documentation](Stage-3_Technical_Documentation.md)
- [Database schema](docs/Zumrah_DB_Design.dbml), [ER diagram](docs/Zumrah_ERD.svg), and [UI mockups](docs/Zumrah_Mockups.png)
- [Backend QA evidence](../qa/backend-qa-evidence/)
- Personal reflections submitted by Basem Tashkandi, Mohammed Aldawsari, Ahmed Alshahrani, and Ali Sayah.
