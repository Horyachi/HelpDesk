using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HelpDesk.Core;
using HelpDesk.Models;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Data
{
    public class EmployeeRepository : IEmployeeRepository
    {
        public async Task<List<Core.Employee>> GetActiveAsync()
        {
            using var db = new DBContext();

            var items = await db.Employees
                .AsNoTracking()
                .Where(e => !e.IsDeleted)
                .OrderBy(e => e.Surname)
                .ThenBy(e => e.Name)
                .ToListAsync();

            return items.Select(MapToDomain).ToList();
        }

        public async Task<Core.Employee?> GetByIdAsync(long id)
        {
            using var db = new DBContext();

            var entity = await db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.IdEmployee == id && !e.IsDeleted);

            return entity == null ? null : MapToDomain(entity);
        }

        public async Task<long> CreateAsync(Core.Employee employee)
        {
            if (string.IsNullOrWhiteSpace(employee.Surname))
            {
                throw new DomainException("Фамилия сотрудника не может быть пустой.");
            }

            if (employee.Surname.Trim().Length > 100)
            {
                throw new DomainException("Длина фамилии не должна превышать 100 символов.");
            }

            if (string.IsNullOrWhiteSpace(employee.Name))
            {
                throw new DomainException("Имя сотрудника не может быть пустым.");
            }

            if (employee.Name.Trim().Length > 100)
            {
                throw new DomainException("Длина имени не должна превышать 100 символов.");
            }

            if (employee.MiddleName != null && employee.MiddleName.Trim().Length > 100)
            {
                throw new DomainException("Длина отчества не должна превышать 100 символов.");
            }

            if (employee.Position != null && employee.Position.Trim().Length > 150)
            {
                throw new DomainException("Длина должности не должна превышать 150 символов.");
            }

            if (employee.Department != null && employee.Department.Trim().Length > 150)
            {
                throw new DomainException("Длина отдела не должна превышать 150 символов.");
            }

            using var db = new DBContext();

            var entity = new Models.Employee
            {
                Surname = employee.Surname.Trim(),
                Name = employee.Name.Trim(),
                MiddleName = string.IsNullOrWhiteSpace(employee.MiddleName)
                    ? null
                    : employee.MiddleName.Trim(),
                Position = string.IsNullOrWhiteSpace(employee.Position)
                    ? null
                    : employee.Position.Trim(),
                Department = string.IsNullOrWhiteSpace(employee.Department)
                    ? null
                    : employee.Department.Trim(),
                IsDeleted = false
            };

            db.Employees.Add(entity);
            await db.SaveChangesAsync();

            return entity.IdEmployee;
        }

        public async Task SoftDeleteAsync(long id)
        {
            using var db = new DBContext();
            using var transaction = await db.Database.BeginTransactionAsync();

            var entity = await db.Employees.FirstOrDefaultAsync(e => e.IdEmployee == id);

            // выполняем мягкое удаление вместо физического удаления строки
            if (entity == null)
            {
                throw new NotFoundException($"Сотрудник с ID={id} не найден.");
            }

            entity.IsDeleted = true;
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        private static Core.Employee MapToDomain(Models.Employee entity)
        {
            return new Core.Employee
            {
                Id = entity.IdEmployee,
                Surname = entity.Surname,
                Name = entity.Name,
                MiddleName = entity.MiddleName,
                Position = entity.Position,
                Department = entity.Department,
                IsDeleted = entity.IsDeleted
            };
        }
    }
}