using System;
using System.Collections.Generic;
using System.Linq;

namespace Hospital
{
    class HospitalSystem
    {
        public class Department
        {
            public Dictionary<string, List<Doctor>> Departments { get; }

            public Department()
            {
                Departments = new Dictionary<string, List<Doctor>>(StringComparer.OrdinalIgnoreCase);
            }

            public void AddDoctor(Doctor doctor)
            {
                if (!Departments.ContainsKey(doctor.DepartmentName))
                    Departments[doctor.DepartmentName] = new List<Doctor>();

                Departments[doctor.DepartmentName].Add(doctor);
            }
        }

        public class Doctor
        {
            public string Name { get; }
            public string DepartmentName { get; }
            public List<Slot> Slots { get; }
            public Queue<Patient> PriorityWaitList { get; }
            public Queue<Patient> NormalWaitList { get; }
            public List<AppointmentHistory> History { get; }

            public Doctor(string name, string department)
            {
                Name = name;
                DepartmentName = department;
                Slots = new List<Slot>();
                PriorityWaitList = new Queue<Patient>();
                NormalWaitList = new Queue<Patient>();
                History = new List<AppointmentHistory>();
            }

            public void SetAvailability(DateTime start, DateTime end, int slotMinutes = 30)
            {
                Slots.Clear();
                DateTime current = start;
                while (current.AddMinutes(slotMinutes) <= end)
                {
                    Slots.Add(new Slot(current, current.AddMinutes(slotMinutes)));
                    current = current.AddMinutes(slotMinutes);
                }
            }

            public Slot GetNextFreeSlot()
            {
                return Slots.FirstOrDefault(s => !s.IsBooked);
            }
        }

        public class Patient
        {
            private static int counter = 1000;
            public int PatientId { get; }
            public string Name { get; }
            public string Email { get; }
            public string Phone { get; }
            public int Age { get; }
            public List<AppointmentHistory> History { get; }

            public Patient(string name, string email, string phone, int age)
            {
                PatientId = ++counter;
                Name = name;
                Email = email;
                Phone = phone;
                Age = age;
                History = new List<AppointmentHistory>();
            }

            public override string ToString() => $"{Name} (ID: {PatientId})";
        }

        public class Slot
        {
            public DateTime Start { get; set; }
            public DateTime End { get; set; }
            public bool IsBooked { get; set; }
            public Patient BookedPatient { get; set; }

            public Slot(DateTime start, DateTime end)
            {
                Start = start;
                End = end;
                IsBooked = false;
            }

            public override string ToString() => $"{Start:HH:mm} - {End:HH:mm}";
        }

        public class AppointmentHistory
        {
            public Doctor Doctor { get; }
            public Slot Slot { get; }
            public DateTime Date { get; }

            public AppointmentHistory(Doctor doctor, Slot slot)
            {
                Doctor = doctor;
                Slot = slot;
                Date = DateTime.Now;
            }
        }

        public class HospitalAdmin
        {
            private Department hospital = new Department();
            private HashSet<string> patientEmails = new HashSet<string>();
            private HashSet<string> patientPhones = new HashSet<string>();

            public HospitalAdmin()
            {
                // Sample doctors
                Doctor d1 = new Doctor("Dr. Smith", "Cardiology");
                Doctor d2 = new Doctor("Dr. John", "Neurology");
                Doctor d3 = new Doctor("Dr. Emma", "Cardiology");

                hospital.AddDoctor(d1);
                hospital.AddDoctor(d2);
                hospital.AddDoctor(d3);

                DateTime today = DateTime.Today;
                d1.SetAvailability(today.AddHours(11), today.AddHours(12));
                d2.SetAvailability(today.AddHours(10), today.AddHours(11));
                d3.SetAvailability(today.AddHours(8.5), today.AddHours(9));
            }

            private string ShowDepartmentsAndSelect()
            {
                var deptList = hospital.Departments.Keys.ToList();
                Console.WriteLine("\nAvailable Departments:");
                for (int i = 0; i < deptList.Count; i++)
                    Console.WriteLine($"{i + 1}. {deptList[i]}");

                int choice;
                while (true)
                {
                    Console.Write("Select Department (number): ");
                    if (int.TryParse(Console.ReadLine(), out choice) &&
                        choice >= 1 && choice <= deptList.Count)
                        return deptList[choice - 1];

                    Console.WriteLine("Invalid choice. Try again.");
                }
            }

            private Patient RegisterPatient()
            {
                Console.Write("Patient Name: ");
                string name = Console.ReadLine().Trim();
                if (string.IsNullOrWhiteSpace(name)) { Console.WriteLine("Invalid name."); return null; }

                Console.Write("Email: ");
                string email = Console.ReadLine().Trim();
                if (!patientEmails.Add(email)) { Console.WriteLine("Email already exists."); return null; }

                Console.Write("Phone: ");
                string phone = Console.ReadLine().Trim();
                if (!patientPhones.Add(phone)) { Console.WriteLine("Phone already exists."); return null; }

                Console.Write("Age: ");
                if (!int.TryParse(Console.ReadLine(), out int age) || age <= 0) { Console.WriteLine("Invalid age."); return null; }

                return new Patient(name, email, phone, age);
            }

            public void BookAppointment()
            {
                Patient patient = RegisterPatient();
                if (patient == null) return;

                string department = ShowDepartmentsAndSelect();

                Console.Write("Priority case? (Y/N): ");
                bool isPriority = Console.ReadLine().Trim().ToUpper() == "Y";

                var doctors = hospital.Departments[department];
                var bestDoctor = doctors
                    .Select(d => new { Doctor = d, Slot = d.GetNextFreeSlot() })
                    .Where(x => x.Slot != null)
                    .OrderBy(x => x.Slot.Start)
                    .FirstOrDefault();

                if (bestDoctor == null)
                {
                    if (isPriority) doctors.First().PriorityWaitList.Enqueue(patient);
                    else doctors.First().NormalWaitList.Enqueue(patient);

                    Console.WriteLine("⚠ No slots available. Added to waitlist.");
                    return;
                }

                bestDoctor.Slot.IsBooked = true;
                bestDoctor.Slot.BookedPatient = patient;

                var history = new AppointmentHistory(bestDoctor.Doctor, bestDoctor.Slot);
                patient.History.Add(history);
                bestDoctor.Doctor.History.Add(history);

                Console.WriteLine("\n✅ Appointment Confirmed");
                Console.WriteLine($"Patient ID: {patient.PatientId}, Name: {patient.Name}");
                Console.WriteLine($"Department: {department}, Doctor: {bestDoctor.Doctor.Name}");
                Console.WriteLine($"Time Slot: {bestDoctor.Slot}, Priority: {(isPriority ? "YES" : "NO")}");
            }

            public void CancelAppointment(int patientId)
            {
                foreach (var dept in hospital.Departments.Values)
                {
                    foreach (var doctor in dept)
                    {
                        var slot = doctor.Slots
                            .FirstOrDefault(s => s.IsBooked && s.BookedPatient.PatientId == patientId);

                        if (slot != null)
                        {
                            slot.IsBooked = false;
                            slot.BookedPatient = null;
                            Console.WriteLine("Appointment cancelled.");

                            Patient next = null;
                            if (doctor.PriorityWaitList.Any()) next = doctor.PriorityWaitList.Dequeue();
                            else if (doctor.NormalWaitList.Any()) next = doctor.NormalWaitList.Dequeue();

                            if (next != null)
                            {
                                slot.IsBooked = true;
                                slot.BookedPatient = next;
                                Console.WriteLine($"🔔 {next.Name}, your appointment is confirmed at {slot}");
                            }
                            return;
                        }
                    }
                }
                Console.WriteLine("Patient ID not found.");
            }

            public void ShowWaitList()
            {
                foreach (var dept in hospital.Departments)
                {
                    Console.WriteLine($"\nDepartment: {dept.Key}");
                    foreach (var doctor in dept.Value)
                    {
                        Console.WriteLine($"Doctor: {doctor.Name}");
                        if (!doctor.PriorityWaitList.Any() && !doctor.NormalWaitList.Any())
                        {
                            Console.WriteLine("  No waiting patients.");
                            continue;
                        }

                        foreach (var p in doctor.PriorityWaitList) Console.WriteLine($"  [Priority] {p}");
                        foreach (var p in doctor.NormalWaitList) Console.WriteLine($"  {p}");
                    }
                }
            }

            public void ViewSlots()
            {
                foreach (var dept in hospital.Departments)
                {
                    Console.WriteLine($"\nDepartment: {dept.Key}");
                    foreach (var doctor in dept.Value)
                    {
                        Console.WriteLine($"Doctor: {doctor.Name}");
                        foreach (var slot in doctor.Slots)
                        {
                            string status = slot.IsBooked ? $"Booked ({slot.BookedPatient.Name})" : "Free";
                            Console.WriteLine($"  {slot.Start:HH:mm} - {slot.End:HH:mm} : {status}");
                        }
                    }
                }
            }

            public void RescheduleDoctor(string doctorName, DateTime newStart, DateTime newEnd)
            {
                var doctor = hospital.Departments.Values.SelectMany(d => d)
                    .FirstOrDefault(d => d.Name.Equals(doctorName, StringComparison.OrdinalIgnoreCase));

                if (doctor == null) { Console.WriteLine("Doctor not found."); return; }

                var affectedPatients = doctor.Slots.Where(s => s.IsBooked).Select(s => s.BookedPatient).ToList();
                doctor.SetAvailability(newStart, newEnd);
                foreach (var patient in affectedPatients)
                {
                    doctor.NormalWaitList.Enqueue(patient);
                    Console.WriteLine($"⏰ {patient.Name}, your appointment was rescheduled.");
                }
            }

            public void GenerateReport()
            {
                Console.WriteLine("\n=== Hospital Report ===");
                foreach (var dept in hospital.Departments)
                {
                    Console.WriteLine($"\nDepartment: {dept.Key}");
                    foreach (var doctor in dept.Value)
                    {
                        Console.WriteLine($"Doctor: {doctor.Name}");
                        Console.WriteLine($"  Total Appointments: {doctor.History.Count}");
                        Console.WriteLine($"  Waiting Patients: Priority={doctor.PriorityWaitList.Count}, Normal={doctor.NormalWaitList.Count}");
                    }
                }
            }
        }

        static void Main()
        {
            HospitalAdmin admin = new HospitalAdmin();
            while (true)
            {
                Console.WriteLine("\n1. Book Appointment");
                Console.WriteLine("2. Cancel Appointment");
                Console.WriteLine("3. Show Waitlist");
                Console.WriteLine("4. View Slots");
                Console.WriteLine("5. Reschedule Doctor");
                Console.WriteLine("6. Generate Report");
                Console.WriteLine("7. Exit");
                Console.Write("Choose: ");

                if (!int.TryParse(Console.ReadLine(), out int choice)) continue;

                switch (choice)
                {
                    case 1: admin.BookAppointment(); break;
                    case 2:
                        Console.Write("Enter Patient ID: ");
                        if (int.TryParse(Console.ReadLine(), out int id)) admin.CancelAppointment(id);
                        break;
                    case 3: admin.ShowWaitList(); break;
                    case 4: admin.ViewSlots(); break;
                    case 5:
                        Console.Write("Doctor Name: ");
                        string name = Console.ReadLine();
                        Console.Write("New Start Hour (0-23): ");
                        int sh = int.Parse(Console.ReadLine());
                        Console.Write("New End Hour (0-23): ");
                        int eh = int.Parse(Console.ReadLine());
                        admin.RescheduleDoctor(name, DateTime.Today.AddHours(sh), DateTime.Today.AddHours(eh));
                        break;
                    case 6: admin.GenerateReport(); break;
                    case 7: return;
                }
            }
        }
    }
}