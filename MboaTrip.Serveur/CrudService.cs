using MboaTrip.Serveur.BaseDeDonnees;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.Fonctionnalites.Crud;

public class BusinessException : Exception
{
    public BusinessException(string message) : base(message) { }
}

public class CrudService<T> where T : BaseEntity
{
    private readonly BaseDeDonneesMboaTrip db;

    public CrudService(BaseDeDonneesMboaTrip db) => this.db = db;

    public List<T> GetAll()
        => db.Set<T>().AsNoTracking().OrderByDescending(x => x.Id).ToList();

    public T? GetById(int id)
        => db.Set<T>().AsNoTracking().FirstOrDefault(x => x.Id == id);

    public T Create(T item)
    {
        db.Set<T>().Add(item);
        Save();
        return item;
    }

    public void Update(T item)
    {
        T existing = db.Set<T>().Find(item.Id) ?? throw new BusinessException("Élément introuvable.");
        item.CreatedAt = existing.CreatedAt;
        db.Entry(existing).CurrentValues.SetValues(item);
        Save();
    }

    public void Delete(int id)
    {
        T e = db.Set<T>().Find(id) ?? throw new BusinessException("Élément introuvable.");
        db.Set<T>().Remove(e);
        Save();
    }

    private void Save()
    {
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex)
        {
            string m = ex.InnerException?.Message ?? ex.Message;
            if (m.Contains("FOREIGN KEY", StringComparison.OrdinalIgnoreCase))
                throw new BusinessException("Impossible : cet élément est utilisé ailleurs.");
            throw;
        }
    }
}
