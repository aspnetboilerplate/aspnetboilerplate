using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Update;

namespace Abp.EntityFrameworkCore;

public class AbpEfCoreDatabase : IDatabase
{
    private static readonly MethodInfo EfCore10CompileQueryExpression = typeof(IDatabase)
        .GetMethod(nameof(CompileQueryExpression), 1, new[] { typeof(Expression), typeof(bool) });

    protected IDatabase InnerDatabase { get; }
    protected AbpEfCoreCurrentDbContext AbpEfCoreCurrentDbContext { get; }
    protected ICurrentDbContext CurrentDbContext { get; }

    public AbpEfCoreDatabase(
        IDatabase innerDatabase,
        AbpEfCoreCurrentDbContext abpEfCoreCurrentDbContext,
        ICurrentDbContext currentDbContext)
    {
        InnerDatabase = innerDatabase;
        AbpEfCoreCurrentDbContext = abpEfCoreCurrentDbContext;
        CurrentDbContext = currentDbContext;
    }

    public virtual int SaveChanges(IList<IUpdateEntry> entries)
    {
        return InnerDatabase.SaveChanges(entries);
    }

    public virtual Task<int> SaveChangesAsync(IList<IUpdateEntry> entries, CancellationToken cancellationToken = default)
    {
        return InnerDatabase.SaveChangesAsync(entries, cancellationToken);
    }

    public virtual Func<QueryContext, TResult> CompileQuery<TResult>(Expression query, bool async)
    {
        using (AbpEfCoreCurrentDbContext.BeginQueryCompilation(CurrentDbContext.Context as AbpDbContext, query))
        {
            return InnerDatabase.CompileQuery<TResult>(query, async);
        }
    }

#pragma warning disable EF9100
    public virtual Expression<Func<QueryContext, TResult>> CompileQueryExpression<TResult>(
        Expression query,
        bool async,
        IReadOnlySet<string> nonNullableReferenceTypeParameters)
    {
        using (AbpEfCoreCurrentDbContext.BeginQueryCompilation(CurrentDbContext.Context as AbpDbContext, query))
        {
            return InnerDatabase.CompileQueryExpression<TResult>(query, async, nonNullableReferenceTypeParameters);
        }
    }

    // EF Core 10 removed the third parameter from IDatabase. The runtime binds this
    // overload to that interface slot even though ABP builds against EF Core 9.
    public virtual Expression<Func<QueryContext, TResult>> CompileQueryExpression<TResult>(Expression query, bool async)
    {
        var compile = EfCore10CompileQueryExpression
            ?? throw new NotSupportedException("This overload requires EF Core 10's IDatabase.CompileQueryExpression.");

        using (AbpEfCoreCurrentDbContext.BeginQueryCompilation(CurrentDbContext.Context as AbpDbContext, query))
        {
            return (Expression<Func<QueryContext, TResult>>)compile.MakeGenericMethod(typeof(TResult))
                .Invoke(InnerDatabase, BindingFlags.DoNotWrapExceptions, null, new object[] { query, async }, null);
        }
    }
#pragma warning restore EF9100
}
