# 🏥 Hospital Management API

A comprehensive RESTful API built with .NET 9 Web API for managing hospital operations including doctors, patients, appointments, and medical records.

## 🚀 Features

- **Authentication & Authorization**: JWT-based authentication with role-based access control
- **Doctor Management**: Register doctors, view profiles, manage patients
- **Patient Management**: Register patients, view medical history, manage profiles
- **Appointment System**: Book, reschedule, and manage appointments
- **Medical Records**: Create, view, and manage patient medical records
- **Role-Based Security**: Separate access levels for Doctors and Patients

## 🛠️ Tech Stack

- **.NET 9 Web API**: Backend framework
- **Entity Framework Core**: ORM for database operations
- **SQL Server**: Database (LocalDB for development)
- **ASP.NET Core Identity**: User management and authentication
- **JWT Bearer**: Token-based authentication
- **BCrypt**: Password hashing
- **Swagger/OpenAPI**: API documentation

## 📋 Prerequisites

- .NET 9 SDK
- SQL Server or SQL Server LocalDB
- Visual Studio 2022 or VS Code

## 🔧 Setup Instructions

### 1. Clone and Navigate
```bash
git clone <repository-url>
cd HospitalManagementAPI
```

### 2. Install Dependencies
```bash
dotnet restore
```

### 3. Update Database Connection
Update the connection string in `appsettings.json` if needed:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=HospitalManagementDB;Trusted_Connection=true;MultipleActiveResultSets=true"
  }
}
```

### 4. Run Database Migrations
```bash
dotnet ef database update
```

### 5. Run the Application
```bash
dotnet run
```

The API will be available at:
- HTTPS: `https://localhost:7000`
- HTTP: `http://localhost:5000`
- Swagger UI: `https://localhost:7000/swagger`

## 📚 API Documentation

### Authentication Endpoints

#### Register Doctor
```http
POST /api/auth/register/doctor
Content-Type: application/json

{
  "fullName": "Dr. John Smith",
  "specialization": "Cardiology",
  "email": "john.smith@hospital.com",
  "phoneNumber": "+1234567890",
  "password": "SecurePass123"
}
```

#### Register Patient
```http
POST /api/auth/register/patient
Content-Type: application/json

{
  "fullName": "Jane Doe",
  "dateOfBirth": "1990-05-15",
  "email": "jane.doe@email.com",
  "phoneNumber": "+1234567891",
  "password": "SecurePass123",
  "doctorId": 1
}
```

#### Login
```http
POST /api/auth/login
Content-Type: application/json

{
  "email": "john.smith@hospital.com",
  "password": "SecurePass123"
}
```

**Response:**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "userType": "Doctor",
  "fullName": "Dr. John Smith",
  "email": "john.smith@hospital.com",
  "doctorId": 1,
  "expiration": "2024-01-20T10:30:00Z"
}
```

### Doctor Endpoints

#### Get All Doctors (Public)
```http
GET /api/doctors
```

#### Get Doctor Details
```http
GET /api/doctors/{id}
```

#### Get Doctor's Patients (Doctor Only)
```http
GET /api/doctors/{id}/patients
Authorization: Bearer {token}
```

#### Get Doctor's Appointments (Doctor Only)
```http
GET /api/doctors/{id}/appointments?date=2024-01-15
Authorization: Bearer {token}
```

### Patient Endpoints

#### Get Patient Details
```http
GET /api/patients/{id}
Authorization: Bearer {token}
```

#### Get Patient's Medical Records
```http
GET /api/patients/{id}/records
Authorization: Bearer {token}
```

### Appointment Endpoints

#### Book Appointment (Patient Only)
```http
POST /api/appointments
Authorization: Bearer {token}
Content-Type: application/json

{
  "doctorId": 1,
  "patientId": 1,
  "appointmentDate": "2024-01-20T14:30:00",
  "notes": "Regular checkup"
}
```

#### Get My Appointments
```http
GET /api/appointments/my?startDate=2024-01-01&endDate=2024-01-31
Authorization: Bearer {token}
```

#### Update Appointment
```http
PUT /api/appointments/{id}
Authorization: Bearer {token}
Content-Type: application/json

{
  "status": "Completed",
  "notes": "Patient showed improvement"
}
```

### Medical Records Endpoints

#### Create Medical Record (Doctor Only)
```http
POST /api/records
Authorization: Bearer {token}
Content-Type: application/json

{
  "patientId": 1,
  "diagnosis": "Hypertension",
  "treatment": "Prescribed medication and lifestyle changes",
  "additionalNotes": "Follow up in 2 weeks"
}
```

#### Get Medical Record
```http
GET /api/records/{id}
Authorization: Bearer {token}
```

#### Get Patient's Medical History
```http
GET /api/records/patient/{patientId}
Authorization: Bearer {token}
```

## 🔐 Authentication & Authorization

### JWT Token Usage
Include the JWT token in the Authorization header:
```http
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Roles & Permissions

#### Doctor Role
- View all doctors (public)
- Manage own profile
- View own patients
- View own appointments
- Create/update/delete medical records for own patients
- Update appointment status

#### Patient Role
- View own profile
- View own medical records
- Book appointments
- View own appointments
- Cancel own appointments

## 🗄️ Database Schema

### Core Entities

#### Doctor
- DoctorId (PK)
- FullName
- Specialization
- Email (Unique)
- PhoneNumber
- PasswordHash

#### Patient
- PatientId (PK)
- FullName
- DateOfBirth
- Email (Unique)
- PhoneNumber
- PasswordHash
- DoctorId (FK)

#### Appointment
- AppointmentId (PK)
- DoctorId (FK)
- PatientId (FK)
- AppointmentDate
- Status (Scheduled/Completed/Cancelled)
- Notes

#### MedicalRecord
- RecordId (PK)
- PatientId (FK)
- DoctorId (FK)
- Diagnosis
- Treatment
- CreatedAt
- AdditionalNotes


## 🔧 Configuration

### JWT Settings (appsettings.json)
```json
{
  "JwtSettings": {
    "Secret": "YourSecretKeyHere",
    "Issuer": "HospitalManagementAPI",
    "Audience": "HospitalManagementAPI",
    "ExpirationInDays": "7"
  }
}
```

### Database Connection
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=HospitalManagementDB;Trusted_Connection=true;MultipleActiveResultSets=true"
  }
}
```

## 🚨 Error Handling

The API returns standard HTTP status codes:
- `200 OK`: Success
- `201 Created`: Resource created
- `400 Bad Request`: Invalid request data
- `401 Unauthorized`: Authentication required
- `403 Forbidden`: Insufficient permissions
- `404 Not Found`: Resource not found
- `500 Internal Server Error`: Server error

## 📝 Development Notes

- All passwords are hashed using BCrypt
- JWT tokens expire after 7 days (configurable)
- Database uses Entity Framework Code First approach
- Role-based authorization is implemented throughout
- CORS is enabled for development

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Submit your changes
5. Submit a pull request

## 📄 License

This project is licensed under the MIT License.
