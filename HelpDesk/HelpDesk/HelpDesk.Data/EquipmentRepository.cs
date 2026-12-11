using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HelpDesk.Core;
using HelpDesk.Models;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Data
{

    public class EquipmentRepository : IEquipmentRepository
    {
        public async Task<List<Core.Equipment>> GetActiveAsync()
        {
            using var db = new DBContext();
            // отбираем только не списанное оборудование
            var items = await db.Equipment
                .AsNoTracking()
                .Where(e => !e.IsDeleted)
                .OrderBy(e => e.InventoryNumber)
                .ToListAsync();

            return items.Select(MapToDomain).ToList();
        }

        public async Task<Core.Equipment?> GetByIdAsync(long id)
        {
            using var db = new DBContext();

            var entity = await db.Equipment
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.IdEquipment == id && !e.IsDeleted);

            return entity == null ? null : MapToDomain(entity);
        }

        public async Task<long> CreateAsync(Core.Equipment equipment)
        {
            // валидация на уровне доступа к данным защищает от падения
            // на ограничениях PostgreSQL при вводе слишком длинных значений
            if (string.IsNullOrWhiteSpace(equipment.InventoryNumber))
            {
                throw new DomainException("Инвентарный номер оборудования не может быть пустым.");
            }

            if (equipment.InventoryNumber.Trim().Length > 50)
            {
                throw new DomainException("Длина инвентарного номера не должна превышать 50 символов.");
            }

            if (string.IsNullOrWhiteSpace(equipment.Name))
            {
                throw new DomainException("Наименование оборудования не может быть пустым.");
            }

            if (equipment.Name.Trim().Length > 200)
            {
                throw new DomainException("Длина наименования оборудования не должна превышать 200 символов.");
            }

            if (equipment.Department != null && equipment.Department.Trim().Length > 150)
            {
                throw new DomainException("Длина отдела не должна превышать 150 символов.");
            }

            using var db = new DBContext();

            bool duplicateExists = await db.Equipment
                .AnyAsync(e => e.InventoryNumber == equipment.InventoryNumber.Trim());

            if (duplicateExists)
            {
                throw new DomainException(
                    $"Оборудование с инвентарным номером «{equipment.InventoryNumber.Trim()}» уже существует.");
            }

            var entity = new Models.Equipment
            {
                InventoryNumber = equipment.InventoryNumber.Trim(),
                Name = equipment.Name.Trim(),
                Department = string.IsNullOrWhiteSpace(equipment.Department)
                    ? null
                    : equipment.Department.Trim(),
                IsDeleted = false
            };

            db.Equipment.Add(entity);
            await db.SaveChangesAsync();

            return entity.IdEquipment;
        }

        public async Task SoftDeleteAsync(long id)
        {
            using var db = new DBContext();
            using var transaction = await db.Database.BeginTransactionAsync();

            var entity = await db.Equipment.FirstOrDefaultAsync(e => e.IdEquipment == id);

            // выполняем мягкое удаление вместо физического удаления строки
            if (entity == null)
            {
                throw new NotFoundException($"Оборудование с ID={id} не найдено.");
            }

            entity.IsDeleted = true;
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        private static Core.Equipment MapToDomain(Models.Equipment entity)
        {
            return new Core.Equipment
            {
                Id = entity.IdEquipment,
                InventoryNumber = entity.InventoryNumber,
                Name = entity.Name,
                Department = entity.Department,
                IsDeleted = entity.IsDeleted
            };
        }
    }
}