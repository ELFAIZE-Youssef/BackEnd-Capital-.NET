<div align="center">
  <img src="ProfilMS/wwwroot/img/logo.png" width="150px" />
  <h1>🚀 PrestActiv</h1>
  <p>An AI-powered Microservices Ecosystem for Consulting and Professional Services Management</p>

  <!-- Badges -->
  ![License](https://img.shields.io/badge/license-MIT-blue.svg)
  ![Version](https://img.shields.io/badge/version-1.0.0-green.svg)
  ![Language](https://img.shields.io/badge/language-C%23-blue.svg)
  ![Framework](https://img.shields.io/badge/framework-.NET%209.0-purple.svg)
</div>

---

## 📖 Table of Contents
- [About](#about)
- [Features](#features)
- [Tech Stack](#tech-stack)
- [Installation](#installation)
- [Usage](#usage)
- [Project Structure](#project-structure)
- [Contributing](#contributing)
- [License](#license)
- [Author](#author)

---

## 🎯 About
**PrestActiv** is a comprehensive enterprise-grade solution built on a microservices architecture to streamline the operations of consulting firms. It covers the entire lifecycle of professional services, from talent acquisition and AI-driven candidate matching to contract management, activity reporting (CRA), and automated billing.

By decoupling business domains into specialized microservices, PrestActiv ensures high scalability, maintainability, and the ability to integrate advanced AI capabilities like OCR and LLM-based profile analysis.

---

## ✨ Features
- 🤖 **AI Profile Matching** — Advanced matching engine using **Ollama (Mistral)** to rank candidates against job descriptions with semantic analysis and scoring.
- 📄 **CV Extraction & OCR** — Automated ingestion of PDF resumes using **Tesseract OCR** and intelligent parsing to build structured talent profiles.
- 📅 **CRA Management** — Full-featured Activity Report (CRA) system for tracking consultant hours, validation workflows, and monthly submissions.
- 🧾 **Automated Billing** — Generates precise invoices by correlating validated activity reports with contract terms and daily rates.
- ✍️ **Contract Generation** — Dynamic PDF generation for client and supplier contracts with customizable templates.
- 🔒 **Secure Identity** — Centralized authentication and authorization service utilizing **JWT** and Role-Based Access Control (RBAC).
- 📂 **Document Processing** — Specialized service for analyzing administrative documents like KBIS and legal IDs.

---

## 🛠️ Tech Stack
| Technology | Purpose |
|------------|---------|
| **C# / .NET 9.0** | Core Development Framework |
| **ASP.NET Core Web API** | Microservices Architecture |
| **Entity Framework Core** | ORM for Database Access |
| **SQL Server** | Relational Database Management |
| **Ollama (Mistral)** | LLM for Semantic Profile Matching |
| **Tesseract OCR** | Optical Character Recognition for CVs |
| **JWT** | Secure Token-based Authentication |
| **Swagger/OpenAPI** | API Documentation & Testing |

---

## 📦 Installation

### Prerequisites
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads)
- [Ollama](https://ollama.com/) (Optional, for AI features)

### Step-by-Step Setup
1. **Clone the repository:**
   ```bash
   git clone https://github.com/KhairatMouhcine/Capital_Conseil-Technologie.git
   cd Capital_Conseil-Technologie
   ```

2. **Restore dependencies:**
   ```bash
   dotnet restore
   ```

3. **Configure Databases:**
   Update the `ConnectionStrings` in each microservice's `appsettings.json` file (e.g., in `ClientMS/appsettings.json`, `ProfilMS/appsettings.json`, etc.).

4. **Initialize AI Models (Optional):**
   If you have Ollama installed, pull the required model:
   ```bash
   ollama pull mistral
   ```

5. **Build the solution:**
   ```bash
   dotnet build
   ```

6. **Run the services:**
   You can run individual services using:
   ```bash
   cd ClientMS
   dotnet run
   ```
   Or launch the entire solution using Visual Studio by setting multiple startup projects.

---

## 🚀 Usage

### API Documentation
Once the services are running, you can access the Swagger UI for each microservice to explore and test the endpoints:
- **Auth Service**: `http://localhost:5000/swagger`
- **Profile Service**: `http://localhost:5004/swagger`
- **Billing Service**: `http://localhost:5009/swagger`
*(Ports may vary based on your local configuration)*

### Core Workflows
1. **Candidate Ingestion**: Upload a CV PDF to the `CvExtractionService` to automatically create a profile in `ProfilMS`.
2. **Matching**: Use the `/match` endpoint in `ProfilMS` with a job description text to find the best consultants for the role.
3. **CRA Submission**: Consultants submit their monthly activity via `CraMicroService`.
4. **Invoicing**: Once a CRA is validated, `FacturationMS` can generate the corresponding invoice automatically.

---

## 📁 Project Structure
```text
.
├── ClientMS/                  # Client relationship management
├── ContratMS/                 # PDF Contract generation service
├── CraMicroService/           # Activity Reports (CRA) management
├── CvExtractionService/       # OCR and CV parsing (Tesseract)
├── DocumentProcessorServiceMS/# KBIS and document analysis
├── DocumentsMS/               # Centralized document storage
├── FacturationMS/             # Invoicing and payment tracking
├── Fournisseur/               # Vendor/Supplier management
├── MissionMS/                 # Assignment and mission tracking
├── ProfilMS/                  # Talent pool and AI matching engine
├── TestAuth/                  # JWT Authentication and RBAC
└── PrestActiv.sln             # Main Solution File
```

---

## 🤝 Contributing
Contributions are welcome! Please open an issue or submit a pull request for any improvements or bug fixes.

---

## 📄 License
This project is licensed under the MIT License.

---

## 👥 Authors

<div align="center">
  <table>
    <tr>
      <td align="center">
        <a href="https://github.com/KhairatMouhcine">
          <img src="https://avatars.githubusercontent.com/KhairatMouhcine?v=4" width="100px;" alt="KHAIRAT Mouhcine"/><br />
          <sub><b>KHAIRAT Mouhcine</b></sub>
        </a>
      </td>
      <td align="center">
        <a href="https://github.com/MessaoudiAya">
          <img src="https://avatars.githubusercontent.com/MessaoudiAya?v=4" width="100px;" alt="MessaoudiAya"/><br />
          <sub><b>MessaoudiAya</b></sub>
        </a>
      </td>
      <td align="center">
        <a href="https://github.com/Bassma02">
          <img src="https://avatars.githubusercontent.com/Bassma02?v=4" width="100px;" alt="Bassma02"/><br />
          <sub><b>Bassma02</b></sub>
        </a>
      </td>
      <td align="center">
        <a href="https://github.com/ELFAIZE-Youssef">
          <img src="https://avatars.githubusercontent.com/ELFAIZE-Youssef?v=4" width="100px;" alt="ELFAIZE Youssef"/><br />
          <sub><b>ELFAIZE Youssef</b></sub>
        </a>
      </td>
    </tr>
  </table>
</div>
