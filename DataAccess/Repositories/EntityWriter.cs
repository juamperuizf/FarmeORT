namespace DataAccess.Repositories;

internal sealed class EntityWriter<TEntity>(FarmeOrtDbContext context)
    where TEntity : class
{
    public void Add(TEntity entity)
    {
        context.Set<TEntity>().Add(entity);
        context.SaveChanges();
    }

    public void Update(TEntity entity)
    {
        context.Set<TEntity>().Update(entity);
        context.SaveChanges();
    }
}
