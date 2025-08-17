// Author: Noman Nawaz Cheema
// Date: 2025-08-16

# API Endpoints Design

## Auth
- POST /api/auth/register
- POST /api/auth/login

## Patients
- GET /api/patients
- GET /api/patients/{id}
- POST /api/patients
- PUT /api/patients/{id}
- DELETE /api/patients/{id}

## Doctors
- GET /api/doctors
- GET /api/doctors/{id}
- POST /api/doctors
- PUT /api/doctors/{id}
- DELETE /api/doctors/{id}

## Visits
- GET /api/visits
  - query: patientName, doctorName, date, type
- GET /api/visits/{id}
- POST /api/visits
- PUT /api/visits/{id}
- DELETE /api/visits/{id}
- GET /api/visits/weekly-summary
- GET /api/visits/by-type-count
- GET /api/visits/by-patient/{patientName}

## Fees
- GET /api/fees/{visitType}
- GET /api/fees

## Activity Logs
- GET /api/activity
- GET /api/activity/{id}

## Notes
- All write endpoints require authentication.
- Role-based access:
  - Admin: full access
  - Receptionist: read + create visit; limited deletes/updates (as per business rules)
