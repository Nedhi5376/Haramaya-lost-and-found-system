# Haramaya University · Lost & Found System

A modernized, frontend-only **Lost & Found Management System** built with **React 18**, **Vite 5**, and **Lucide React**, preserving the Haramaya University emerald heritage brand with academic gold accents and strict **role-based access control (RBAC)**.

> All data is mocked client-side and persisted automatically in `localStorage`. Use **Reset demo data** from the sidebar or profile menu anytime to restore the initial sample records.

## Quick Start

```bash
npm install
npm run dev
```

Build for production:

```bash
npm run build
```

## Tech Stack

- **React 18** (`react`, `react-dom`) — component architecture & Context API state
- **React Router** (`react-router-dom`) — URL routing, Back/Forward & route-level code splitting
- **Vite 5** (`@vitejs/plugin-react`) — fast dev server & production bundling
- **Lucide React** — crisp UI iconography
- **Vanilla CSS Design System** — CSS custom properties (`tokens.css`), modular layers, responsive layout & `@media print` receipt support

## Role-Based Workspaces & Demo Accounts

Sign in using any password on the login screen (or pick a quick demo account card). New self-registered accounts are always created as **Campus User** with their own isolated `U-xxxx` ID. Inactive accounts are blocked from signing in.

| Account | Email | Account ID | Role | Permissions |
| --- | --- | --- | --- | --- |
| Yihune Baley | `yihune.baley@haramaya.edu.et` | `U-0149` | **Campus User** | Browse public catalog, report lost/found items, view **own** reports & claims, submit claims |
| Nadhi Jamel | `nadhi.jamel@haramaya.edu.et` | `U-0007` | **Lost & Found Officer** | Desk queue, found-item intake & storage assignment, match review, claim verification, handover receipts |
| Burka Muhammed | `burka.muhammed@haramaya.edu.et` | `U-0002` | **Administrator** | System overview & analytics, manage users (add/edit/activate), audit log inspection & CSV export |
| Dawit Alemu | `dawit.alemu@haramaya.edu.et` | `U-0164` | Campus User *(Inactive)* | Blocked at sign-in until reactivated by an administrator |

Switching roles requires **Sign out / Switch account** — there is no unauthenticated role switcher inside active sessions. Unauthorized route access is blocked, shows an **Access Denied** screen, and writes a `Security` / `Blocked` entry to the audit log.

## Layer Responsibilities

| Folder | Responsibility |
| --- | --- |
| **`src/config/`** | Centralized `VITE_*` environment values (`env.js`) |
| **`src/constants/`** | Single source of truth for roles, statuses, upload limits, and default lists |
| **`src/api/`** | HTTP client, REST endpoint map, per-domain API modules, and mock folder |
| **`src/app/`** | Router wiring, URL path helpers, RBAC route guards, and root providers |
| **`src/context/`** | Focused state providers (`Auth`, `ReferenceData`, `Store`, `Toast`) |
| **`src/components/`** | Reusable app-wide UI primitives, layout shell, brand emblem, and item visuals |
| **`src/features/`** | Role/domain screens with co-located `components/` sub-folders |
| **`src/hooks/`** | Shared stateful hooks (localStorage, debounce, disclosure, Escape key, command search) |
| **`src/data/`** | Static demo/seed fixtures used while running in mock mode |
| **`src/styles/`** | Layered CSS design system loaded in strict cascade order |
| **`src/utils/`** | Pure helper functions (dates, IDs, match scoring, CSV export, RBAC checks) |

## Full Folder Structure

```text
frontend/
├── .env.development                     # Local mock-vs-live toggle (VITE_USE_MOCK_API=true)
├── .env.example                         # Environment template for ASP.NET Core Web API
├── .gitignore                           # Ignores node_modules, dist, and local env overrides
├── index.html                           # App entry HTML & Google Fonts
├── jsconfig.json                        # @/ path alias support for editors
├── package.json                         # Dependencies & npm scripts
├── package-lock.json                    # Locked dependency tree
├── vite.config.js                       # Vite + React plugin & @/ alias config
├── README.md                            # Project documentation
└── src/
    ├── main.jsx                         # React StrictMode root mount & CSS imports
    ├── config/
    │   └── env.js                       # Centralized VITE_* environment config
    ├── constants/
    │   ├── index.js                     # Barrel export for all constants
    │   ├── limits.js                    # Photo upload max size & allowed MIME types (US-03)
    │   ├── roles.js                     # Contract role names, ID map, demo IDs & role metadata
    │   ├── statuses.js                  # Contract status enums & badge tone mapping
    │   └── ui.js                        # Default categories, locations, storage slots & claim steps
    ├── api/
    │   ├── apiClient.js                 # Fetch wrapper with JWT Bearer & ApiResponse<T> envelope
    │   ├── endpoints.js                 # All US-01 through US-14 REST endpoints
    │   ├── index.js                     # Combined apiService facade + named domain exports
    │   ├── mocks/
    │   │   └── README.md                # Placeholder for contract-matched mock handlers
    │   └── modules/
    │       ├── activity.api.js          # US-12 personal activity endpoint
    │       ├── admin.api.js             # US-13 users, categories & locations CRUD endpoints
    │       ├── auth.api.js              # US-01/02 register, login (saves JWT) & logout
    │       ├── claims.api.js            # US-09 submit ownership claim endpoint
    │       ├── foundItems.api.js        # US-04/06 create & search found items endpoints
    │       ├── lostReports.api.js       # US-03/05 create, edit & cancel lost report endpoints
    │       ├── officer.api.js           # US-07/08/10/11 verify, match, review & handover endpoints
    │       └── reports.api.js           # US-14 summary & aging report endpoint
    ├── app/
    │   ├── App.jsx                      # Workspace routing, lazy pages & action handlers
    │   ├── guards.jsx                   # RouteGuard rendering AccessDenied when unauthorized
    │   ├── providers.jsx                # Root ErrorBoundary, BrowserRouter & context providers
    │   └── routes.js                    # Sidebar menu, role map & URL path helpers
    ├── components/
    │   ├── brand/
    │   │   └── BrandLogo.jsx            # Haramaya Lost & Found emerald & gold SVG emblem
    │   ├── items/
    │   │   ├── ItemCard.jsx             # Catalog grid card component
    │   │   └── ItemVisual.jsx           # Category-themed icon placeholder / uploaded photo
    │   ├── layout/
    │   │   ├── AppShell.jsx             # Persistent workspace layout & Ctrl+K shortcut
    │   │   ├── CommandPalette.jsx       # Role-scoped quick search modal (Ctrl+K)
    │   │   ├── Sidebar.jsx              # Role navigation rail & mobile slide-out drawer
    │   │   └── TopBar.jsx               # Search trigger, role badge, notifications & profile menu
    │   └── ui/
    │       ├── index.js                 # Barrel export for shared UI primitives
    │       ├── AccessDenied.jsx         # Restricted-route fallback card
    │       ├── Badge.jsx                # Semantic status pill badge
    │       ├── Button.jsx               # Reusable button variants & sizes
    │       ├── Card.jsx                 # Card, CardHeader & KeyValueList primitives
    │       ├── EmptyState.jsx           # Clean empty/zero-result states
    │       ├── ErrorBoundary.jsx        # Render error boundary fallback
    │       ├── Field.jsx                # Unified input, select, textarea & icon field
    │       ├── Modal.jsx                # Accessible Modal & slide-over Drawer
    │       ├── StatCard.jsx             # Dashboard KPI metric card
    │       ├── Stepper.jsx              # 4-step claim progress tracker
    │       └── Table.jsx                # Responsive data table with row actions
    ├── context/
    │   ├── AuthContext.jsx              # Active session, live role derivation, sign-in/up/out
    │   ├── ReferenceDataContext.jsx     # Active/all categories & locations + CRUD actions
    │   ├── StoreContext.jsx             # Atomic domain store (useLocalStorage persisted)
    │   └── ToastContext.jsx             # Memoized toast notification queue with timer cleanup
    ├── data/
    │   └── mockData.js                  # Structured mock dataset & monthly stats
    ├── features/
    │   ├── auth/
    │   │   ├── components/
    │   │   │   ├── AuthHero.jsx         # Left-side branding, headline & summary stats
    │   │   │   └── DemoAccountPicker.jsx # Quick demo account selector cards
    │   │   └── AuthPage.jsx             # Split-screen sign-in & Campus User registration
    │   ├── campus/
    │   │   ├── components/
    │   │   │   ├── BrowseFilterBar.jsx  # Catalog search, date/location filters & category chips
    │   │   │   ├── BrowseTableView.jsx  # Table layout for browse catalog results
    │   │   │   ├── LiveMatchPanel.jsx   # Real-time match suggestions while filing lost reports
    │   │   │   ├── PhotoUploadField.jsx # JPG/PNG <= 2 MB upload & preview field
    │   │   │   └── ReportDetailDrawer.jsx # View, edit & cancel drawer for own lost reports
    │   │   ├── BrowseItems.jsx          # Debounced search, category chips, sorting & grid/table toggle
    │   │   ├── CampusOverview.jsx       # Hero, match alerts, KPIs & recent activity
    │   │   ├── ClaimForm.jsx            # Ownership evidence form & attachment picker
    │   │   ├── ClaimSubmitted.jsx       # Post-submission claim confirmation & stepper
    │   │   ├── ItemDetails.jsx          # Public item details & claim call-to-action
    │   │   ├── MyClaims.jsx             # Owner-scoped 4-step claim tracker
    │   │   ├── MyReports.jsx            # Owner-scoped reports table & detail drawer
    │   │   └── ReportForm.jsx           # Lost/found form with live smart matching & photo preview
    │   ├── officer/
    │   │   ├── components/
    │   │   │   ├── HandoverConfirmModal.jsx # Final confirmation modal before completing return
    │   │   │   └── HandoverQueueSidebar.jsx # Approved claims queue ready for pickup
    │   │   ├── ClaimReview.jsx          # Evidence vs desk inspection verification workflow
    │   │   ├── HandoverForm.jsx         # ID check & confirmation modal for item return
    │   │   ├── IntakeForm.jsx           # Custody intake, storage slot picker & publish
    │   │   ├── MatchReview.jsx          # Side-by-side comparison & similarity score meter
    │   │   ├── OfficerOverview.jsx      # Filterable live work queue & desk KPIs
    │   │   └── ReturnReceipt.jsx        # Printable official handover receipt (RT-xxxx)
    │   ├── reports/
    │   │   ├── components/
    │   │   │   ├── CategoryBreakdownCard.jsx # Inventory counts bar list by category
    │   │   │   ├── LocationActivityCard.jsx  # Lost/found/returned comparison by location
    │   │   │   ├── MonthlyRecoveryChart.jsx  # Monthly reported vs returned bar chart
    │   │   │   ├── StatusLifecycleCard.jsx   # Stacked status distribution bar & legend
    │   │   │   └── UnclaimedAgingCard.jsx    # Unclaimed item age buckets & oldest list
    │   │   └── SummaryReports.jsx       # Shared US-14 analytics view (Officer + Admin)
    │   └── admin/
    │       ├── components/
    │       │   ├── AddUserModal.jsx     # Modal form to create a new user account
    │       │   ├── EditUserDrawer.jsx   # Slide-over drawer to edit role, status & department
    │       │   ├── RecentAuditCard.jsx  # Latest 5 audit events table card on dashboard
    │       │   └── ReferenceDataModal.jsx # Reusable add/edit modal for categories & locations
    │       ├── AdminOverview.jsx        # Admin dashboard wrapping SummaryReports + audit
    │       ├── AuditLog.jsx             # Filterable event log, JSON modal & CSV export
    │       ├── ManageReferenceData.jsx  # Categories & locations CRUD management
    │       └── ManageUsers.jsx          # User directory, add modal & slide-over edit drawer
    ├── hooks/
    │   ├── index.js                     # Barrel export for reusable hooks
    │   ├── useCommandSearch.js          # Role-scoped debounced search for CommandPalette
    │   ├── useDebounce.js               # Debounced value hook
    │   ├── useDisclosure.js             # Open/close state helper for modals/drawers
    │   ├── useEscapeKey.js              # Shared Escape-key dismissal hook for modals & palette
    │   └── useLocalStorage.js           # Safe localStorage state hook with normalizer support
    ├── styles/
    │   ├── tokens.css                   # Brand colors, typography, radii, shadows & motion
    │   ├── base.css                     # Reset, typography helpers, animations & print CSS
    │   ├── layout.css                   # App shell, sidebar, topbar & responsive rules
    │   ├── primitives.css               # Cards, grids, stat cards, buttons & badges
    │   ├── forms-tables.css             # Forms, filter chips, tables & segmented toggle
    │   ├── feedback.css                 # Stepper, callouts, detail KV lists & empty states
    │   ├── overlays.css                 # Modal, drawer, command palette & toasts
    │   ├── widgets.css                  # Item visuals, category themes, item cards & match meter
    │   ├── charts.css                   # Recovery trend, category/location/aging charts & animations
    │   └── pages.css                    # Auth split, hero banner, receipt & chart styles
    └── utils/
        ├── csv.js                       # RFC 4180 CSV export helper
        ├── date.js                      # Date/time formatting & ISO helpers
        ├── id.js                        # Sequential ID generator & initials helper
        ├── matching.js                  # Weighted lost/found similarity scoring
        └── rbac.js                      # Permissions matrix, role helpers & route access checks
```

## Key Features

- **Strict Role-Based Access Control (RBAC)** — Route guards, scoped data/search visibility, self-demotion protection for active admins, and blocked-access audit logging.
- **Smart Inventory Matching** — Real-time weighted similarity scoring (category, location, keyword overlap, date proximity) both while typing a lost report and inside the officer Match Review view.
- **End-to-End Frontend Workflows** — Report → Intake → Match → Claim → Review → Handover → Printable Receipt (`RT-xxxx`), all updating shared state, notifications, sidebar counts, and the audit log.
- **Command Palette (`Ctrl+K`)** — Role-scoped instant jump to authorized pages, items, reports, claims, users, and audit events.
- **Responsive & Print Ready** — Mobile slide-out navigation drawer and clean print styling for official handover receipts.
