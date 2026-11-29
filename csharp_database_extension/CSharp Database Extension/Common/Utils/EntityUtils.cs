using System.Collections;
using System.Reflection;

using CSharp_Database_Extension.Common.Attributes;
using CSharp_Database_Extension.Common.Attributes.Abstractions.Interfaces;
using CSharp_Database_Extension.Common.Errors;
using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;

using CSharp_Extension.Errors;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CSharp_Database_Extension.Common.Utils;

/// <inheritdoc/>
public class EntityUtils
    : IEntityUtils {

    /// <summary>
    ///     Database utils dependency.
    /// </summary>
    readonly IDatabaseUtils _databaseUtils;

    /// <summary>
    ///     Creates a new instance.
    /// </summary>
    public EntityUtils(IDatabaseUtils databaseUtils) {
        _databaseUtils = databaseUtils;
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the dbSet couldn't be found for the relation entity.
    ///     Thrown when a relation Entity is being tried to be created automatically.
    ///     Thrown when the relation isn´t a IEntity implementation neither a Collection of IEntity.
    /// </exception>
    /// <exception cref="Exception">
    ///     Thrown when the relation entity couldn't be found in the dbContext.
    /// </exception>
    public async Task<TEntity> Sanitize<TEntity>(DbContext dbContext, TEntity entity)
        where TEntity : IEntity {

        Type entityType = entity.GetType();
        PropertyInfo[] entityTypeProps = entityType.GetProperties();

        // Getting entity relations for sanitization.. 
        IEnumerable<PropertyInfo> entityRelations = entityTypeProps.Where(
                entityTypeProp => {
                    EntityRelationAttribute? relationAttr = entityTypeProp.GetCustomAttribute<EntityRelationAttribute>();

                    return relationAttr != null;
                }
            );

        // Sanitizing reltions process.
        foreach (PropertyInfo entityRelation in entityRelations) {
            object? entityRelValue = entityRelation.GetValue(entity);
            if (entityRelValue is null) {
                continue;
            }

            Type relType = entityRelation.PropertyType;
            bool isEntity = relType.IsAssignableTo(typeof(IEntity));
            bool isCollectionOfEntities = false;

            if (!isEntity) {
                Type genericDefinition = relType.GetGenericTypeDefinition();
                bool isCollection = genericDefinition.IsAssignableTo(typeof(ICollection<>));

                if (isCollection) {
                    Type elementType = relType.GetGenericArguments()[0];
                    isCollectionOfEntities = typeof(IEntity).IsAssignableFrom(elementType);
                }
            }

            if (!isEntity && !isCollectionOfEntities) {
                throw new SystemError(
                    Constants.ErrorMessages.EntityUnhandled,
                    data: new Dictionary<string, object?> {
                        { nameof(relType), relType },
                        { nameof(entityType), entityType },
                    }
                );
            }

            if (isEntity) {
                IEntity relEntity = (IEntity)entityRelValue;

                if (relEntity.Id <= 0) {
                    throw new SystemError(Constants.ErrorMessages.EntityRelationsCreationNotSupported);
                }

                IQueryable<IEntity> dbSet = _databaseUtils.GetDbSet(dbContext, relEntity.GetType());

                IEntity dbRelEntity = dbSet.Where(
                        entity => entity.Id == relEntity.Id
                    )
                    .FirstOrDefault()
                    ?? throw new DepotError<IEntity>(DepotErrorEvents.UNFOUND);

                entityRelation.SetValue(entity, dbRelEntity);
                EntityEntry entityEntry = dbContext.Entry(dbRelEntity);
                if (entityEntry.State == EntityState.Detached) {
                    entityEntry.State = EntityState.Unchanged;
                }
            } else {
                // --> At this point we already know it's a collection relation.
                IEnumerable<IEntity> relCollection = (IEnumerable<IEntity>)entityRelValue;
                if (!relCollection.Any())
                    continue;

                IEnumerable<object> dbRelCollection = [];
                Type relEntityType = relCollection.First().GetType();
                IQueryable<IEntity> dbSet = _databaseUtils.GetDbSet(dbContext, relEntityType);

                foreach (IEntity relEntity in relCollection) {

                    IEntity dbRelEntity = dbSet.Where(
                            entity => entity.Id == relEntity.Id
                        )
                        .FirstOrDefault()
                        ?? throw new SystemError($"Couldn't find relation entity ({relEntity.GetType().Name})[{relEntity.Id}]", null); ;

                    EntityEntry relEntityEntry = dbContext.Entry(dbRelEntity);
                    if (relEntityEntry.State == EntityState.Detached) {
                        relEntityEntry.State = EntityState.Unchanged;
                    }

                    dbRelCollection = dbRelCollection.Append(dbRelEntity);
                }

                object castedCollection = typeof(Enumerable)
                    .GetMethod("Cast")?
                    .MakeGenericMethod(relEntityType)
                    .Invoke(null,
                        [
                            dbRelCollection
                        ]
                    )
                    ?? throw new SystemError($"Unable to cast IEntity to Entity type object", null);

                castedCollection = typeof(Enumerable)
                    .GetMethod("ToList")?
                    .MakeGenericMethod(relEntityType)
                    .Invoke(
                        null,
                        [
                            castedCollection
                        ]
                    )
                    ?? throw new SystemError("Unable to convert entity collection", null);

                entityRelation.SetValue(entity, castedCollection);
            }
        }

        return entity;
    }

    /// <inheritdoc/>
    public PropertyInfo[] GetRelationMembers(IEntity entity, string relationName = "", Type? targetType = null) {
        Type entityType = entity.GetType();

        IEnumerable<PropertyInfo> relProps = entityType
            .GetProperties()
            .Where(
                    entityProp => {
                        IEnumerable<IRelationAttribute> attrs = entityProp
                            .GetCustomAttributes(inherit: true)
                            .OfType<IRelationAttribute>();


                        IRelationAttribute? attr = attrs.FirstOrDefault();
                        if (attr is null)
                            return false;

                        Type relType = entityProp.PropertyType;

                        if (
                            !string.IsNullOrWhiteSpace(relationName)
                            && entityProp.Name != relationName
                        ) {
                            return false;
                        }

                        if (targetType != null) {
                            if (!relType.IsAssignableTo(typeof(IEnumerable)) && relType != targetType)
                                return false;


                            // --> Here we know is a collection.
                            Type tarRelEntityType = relType
                                .GetInterfaces()
                                .FirstOrDefault(
                                    tarRelCollTypeInterface =>
                                        tarRelCollTypeInterface.IsGenericType
                                        && tarRelCollTypeInterface.GetGenericTypeDefinition() == typeof(IEnumerable)
                                )
                                !.GetGenericArguments()[0];

                            if (tarRelEntityType != targetType)
                                return false;
                        }

                        return true;
                    }
                );

        return [.. relProps];
    }
}
