<div align="center">

# 🎓 Haramaya University — Lost and Found Item Management System


![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![SQLite](https://img.shields.io/badge/SQLite-11%20Runtime%20Tables-003B57?style=for-the-badge&logo=sqlite&logoColor=white)
![JWT Auth](https://img.shields.io/badge/Auth-JWT%20%2B%20RBAC-000000?style=for-the-badge&logo=jsonwebtokens&logoColor=white)
![Status](https://img.shields.io/badge/Status-In%20Development-2EA44F?style=for-the-badge)

*A centralized web application replacing paper registers, notice boards, and informal social media groups at Haramaya University.*

[API Contract](./docs/api-contract.md) · [Backend Modules](./docs/backend-modules.md) · [Gap Analysis](./docs/gap-analysis.md) · [Git Workflow](./docs/contributing.md) · [Figma Design](https://www.figma.com/proto/LzFrCUXJXqaY07UIt0jJk4/Untitled?node-id=3-17&t=6Gac4TVV9RDKXluM-0&scaling=min-zoom&content-scaling=fixed&page-id=0%3A1&starting-point-node-id=3%3A2&show-proto-sidebar=1)

</div>

---

## 📌 Overview

The **Lost and Found Item Management System** enables the Haramaya University community to report, verify, match, claim, and return lost and found belongings in one place with full handover traceability.

- **3 User Roles:** `Campus User`, `Lost & Found Officer`, `System Administrator`
- **14 User Stories:** `US-01` through `US-14` (Mini-SRS Baseline)
- **Database:** 11 runtime tables in SQLite, including audit events and notifications; the original Deliverable 2 SQL Server baseline has 9 tables

---

## 🔗 Project Links & Documentation

| Resource | Location | Description |
| :--- | :--- | :--- |
| **GitHub Repository** | [nedhi5376/haramaya-lost-and-found-system](https://github.com/nedhi5376/haramaya-lost-and-found-system) | Main monorepo (`backend/`, `frontend/`, `docs/`) |
| **API Contract** | [`docs/api-contract.md`](./docs/api-contract.md) | Shared endpoints, JSON envelopes, frontend integration notes, and mock strategy |
| **Backend Modules** | [`docs/backend-modules.md`](./docs/backend-modules.md) | Module-by-module operations, business rules, and status flows |
| **Latest Backend Integration Update (2026-12-30)** | [`docs/backend-update-2026-12-30.md`](./docs/backend-update-2026-12-30.md) | Current API roles, endpoints, frontend integration notes, and verification |
| **Gap Analysis** | [`docs/gap-analysis.md`](./docs/gap-analysis.md) | Fixed gaps, remaining backlog, and verification snapshot |
| **Git Workflow** | [`docs/contributing.md`](./docs/contributing.md) | Branching, commit prefixes, and conflict prevention |
| **UI/UX Design** | [Figma Prototype](https://www.figma.com/proto/LzFrCUXJXqaY07UIt0jJk4/Untitled?node-id=3-17&t=6Gac4TVV9RDKXluM-0&scaling=min-zoom&content-scaling=fixed&page-id=0%3A1&starting-point-node-id=3%3A2&show-proto-sidebar=1) | Figma screens mapped to `US-01` – `US-14` |
| **Baseline Docs** | `miniSRS_group20.pdf` · `Group20_Deliverable2.pdf` | Official Mini-SRS and SQL Server Logical Schema |

---

## 🛠 Technology Stack

- **Backend:** C#, ASP.NET Core Web API (REST) — 50 documented operations, `/swagger` in Development
- **Database:** SQLite for local development (`Data Source=haramaya_lost_found.db`); runtime has 11 tables (original 9 plus audit events and notifications). Deliverable 2's SQL Server schema remains the conceptual deployment baseline.
- **Frontend:** Web SPA (in `/frontend`)
- **Security:** JWT Bearer Tokens with live user/role revalidation, BCrypt password hashing (8–72 chars), role-based authorization, private item details hidden from Campus Users, masked handover ID numbers, JPEG/PNG magic-byte upload checks

---

## 👥 Team Structure & Ownership

| Member | Role | Assigned Ownership | Branch |
| :--- | :--- | :--- | :---: |
| **Yihune Belay** | Project Coordinator & Backend Core | `backend/` scaffold, SQL Server `AppDbContext`, `/docs/api-contract.md`, Auth (`US-01`, `US-02`), Claim Review (`US-10`), Handover (`US-11`), Dashboard (`US-12`), Reports (`US-14`), BE PR reviews | `backend` |
| **Burka Mahammed** | Backend Developer | SQL Server migration & seed verification, Lost/Found Reports (`US-03`–`US-05`), Search (`US-06`), Verification (`US-07`), Matching (`US-08`), Submit Claim (`US-09`), Admin Users & Ref Data (`US-13`) | `backend` |
| **Nedhi Jemal** | Frontend Core | `frontend/` scaffold, routing, `AuthContext`, API client + mock toggle, Auth/Search/Officer/Admin/Reports pages (`US-01`, `US-02`, `US-06`–`US-08`, `US-10`, `US-11`, `US-13`, `US-14`), FE PR reviews | `frontend` |
| **Nejash Anwar** | Frontend Developer | Reusable UI components (`StatusBadge`, `Modal`, `EmptyState`, tables/inputs), Lost/Found forms (`US-03`–`US-05`), Claim modal (`US-09`), My Activity 3-tab Dashboard (`US-12`), mobile responsiveness | `frontend` |

---

## 📂 Repository Structure

```text
haramaya-lost-and-found-system/
├── docs/
│   ├── api-contract.md        # Shared Backend–Frontend API agreement + frontend integration notes
│   ├── backend-modules.md     # Backend module/operation guide
│   ├── gap-analysis.md        # Gap analysis, fixed items & remaining backlog
│   └── contributing.md        # Git branching, prefixes & conflict rules
├── backend/                   # ASP.NET Core Web API + SQLite (local dev; SQL Server conceptual baseline)
├── frontend/                  # Web SPA + Mock API layer
└── README.md
