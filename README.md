<div align="center">

# 🎓 Haramaya University — Lost and Found Item Management System


![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/Microsoft%20SQL%20Server-3NF%20%7C%209%20Tables-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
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
- **9 Normalized Tables (3NF):** 16 foreign keys with `ON DELETE NO ACTION`

---

## 🔗 Project Links & Documentation

| Resource | Location | Description |
| :--- | :--- | :--- |
| **GitHub Repository** | [nedhi5376/haramaya-lost-and-found-system](https://github.com/nedhi5376/haramaya-lost-and-found-system) | Main monorepo (`backend/`, `frontend/`, `docs/`) |
| **API Contract** | [`docs/api-contract.md`](./docs/api-contract.md) | Shared endpoints, JSON envelopes, frontend integration notes, and mock strategy |
| **Backend Modules** | [`docs/backend-modules.md`](./docs/backend-modules.md) | Module-by-module operations, business rules, and status flows |
| **Latest Backend Update (2026-12-28)** | [`docs/backend-update-2026-12-28.md`](./docs/backend-update-2026-12-28.md) | What changed today, what frontend must apply, and what is NOT implemented yet |
| **Gap Analysis** | [`docs/gap-analysis.md`](./docs/gap-analysis.md) | Fixed gaps, remaining backlog, and verification snapshot |
| **Git Workflow** | [`docs/contributing.md`](./docs/contributing.md) | Branching, commit prefixes, and conflict prevention |
| **UI/UX Design** | [Figma Prototype](https://www.figma.com/proto/LzFrCUXJXqaY07UIt0jJk4/Untitled?node-id=3-17&t=6Gac4TVV9RDKXluM-0&scaling=min-zoom&content-scaling=fixed&page-id=0%3A1&starting-point-node-id=3%3A2&show-proto-sidebar=1) | Figma screens mapped to `US-01` – `US-14` |
| **Baseline Docs** | `miniSRS_group20.pdf` · `Group20_Deliverable2.pdf` | Official Mini-SRS and SQL Server Logical Schema |

---

## 🛠 Technology Stack

- **Backend:** C#, ASP.NET Core Web API (REST) — 50 documented operations, `/swagger` in Development
- **Database:** SQLite for local development (`Data Source=haramaya_lost_found.db`, 9-table 3NF baseline); Deliverable 2's Microsoft SQL Server schema is the conceptual deployment baseline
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
