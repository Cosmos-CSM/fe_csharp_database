using System.Reflection;

using Microsoft.EntityFrameworkCore;

namespace CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;

/// <summary>
///     Represents utilities provider for [Entity] scoped operations.
/// </summary>
public interface IEntityUtils {

    /// <summary>
    ///     Sanitizes the entity relations to ensure that they are correctly tracked from the database and avoid the creation of relation entities wrongly given through the main entity.
    /// </summary>
    /// <typeparam name="TEntity">
    ///     Type of the Main Entity to be sanitized.
    /// </typeparam>
    /// <param name="dbContext">
    ///     Database context handler for Entity to be sanitized.
    /// </param>
    /// <param name="entity">
    ///     Entity instance to be sanitized
    /// </param>
    /// <returns>
    ///     Sanitized entity instance.
    /// </returns>
    Task<TEntity> Sanitize<TEntity>(DbContext dbContext, TEntity entity) where TEntity : IEntity;


    /// <summary>
    ///     Gets given <paramref name="entity"/> members that are relations with another entities.
    /// </summary>
    /// <param name="entity">
    ///     Main entity to get its relation members.
    /// </param>
    /// <param name="relationName">
    ///     Filter to get specific relation member by name.
    /// </param>
    /// <param name="targetType">
    ///     Filter to get specific relation member by their target entity type.
    /// </param>
    /// <returns>
    ///     Entity relation members. 
    /// </returns>
    PropertyInfo[] GetRelationMembers(IEntity entity, string relationName = "", Type? targetType = null);
}
