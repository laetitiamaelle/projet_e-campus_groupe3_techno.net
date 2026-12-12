namespace eCampus.Core.Interfaces;

/// <summary>Accès générique aux données ; les modules ajouteront leurs repositories spécialisés.</summary>
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id);
    Task<IReadOnlyList<T>> ListAsync();
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
    Task SaveAsync();
}