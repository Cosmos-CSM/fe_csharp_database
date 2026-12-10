using System.Linq.Expressions;
using System.Reflection;

using CSharp_Database_Extension;
using CSharp_Database_Extension.Common.Errors;
using CSharp_Database_Extension.Common.Utils;
using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;
using CSharp_Database_Extension.Depots.Abstractions.Interfaces;
using CSharp_Database_Extension.Depots.Models;
using CSharp_Database_Extension.Depots.ViewFilters;

using CSharp_Database_Extension_Testing.Disposing;
using CSharp_Database_Extension_Testing.Disposing.Abstractions.Bases;
using CSharp_Database_Extension_Testing.Disposing.Abstractions.Interfaces;
using CSharp_Database_Extension_Testing.Managers;
using CSharp_Database_Extension_Testing.Models;

using CSharp_Extension.Common.Utils;
using CSharp_Extension.Common.Utils.Abstractions.Interfaces;
using CSharp_Extension.Errors;

using Xunit;
using Xunit.Sdk;

namespace CSharp_Database_Extension_Testing.Abstractions.Bases;

/// <summary>
///     Represents a testing base class for a data source depot.
/// </summary>
/// <typeparam name="TEntity">
///     Type of the <see cref="IEntity"/> being tested.
/// </typeparam>
/// <typeparam name="TDepot">
///     Type of the <see cref="IDepot{TEntity}"/> being tested.
/// </typeparam>
/// <typeparam name="TDatabase">
///     Type of the <see cref="CSharp_Database_Extension.Abstractions.Interfaces.IDatabase"/> handling the <typeparamref name="TDepot"/>.
/// </typeparam>
public abstract class DepotIntegrationTestsBase<TEntity, TDepot, TDatabase>
    : MultiDatabaseProviderTests<TDatabase>
    where TEntity : class, IEntity, new()
    where TDepot : IDepot<TEntity>
    where TDatabase : DatabaseBase<TDatabase> {

    /// <summary>
    ///     Stores the most valid evaluable property from the current  <typeparamref name="TEntity"/>. used for ordering and filtering at View operations and evaluate their quality.
    /// </summary>
    protected readonly PropertyInfo _evaluableProperty;

    /// <summary>
    ///     Entity utils dependency.
    /// </summary>
    protected readonly IEntityUtils _entityUtils;

    // --> Runtime dependencies 

    /// <summary>
    ///     Testing data store manager dependency.
    /// </summary>
    private TestingStoreManager? StoreManager { get; set; }
    /// <summary>
    ///     Safe getter for testing store manager.
    /// </summary>
    protected TestingStoreManager SafeStoreManager {
        get {
            if (StoreManager == null)
                throw new SystemError("Store manager not initialized correctly");

            return StoreManager;
        }
    }

    /// <summary>
    ///     Generates a new behavior base for <see cref="DepotIntegrationTestsBase{TMigrationSet, TMigrationDepot, TMigrationDatabases}"/>.
    /// </summary>
    /// <param name="dbUtils">
    ///     Database utils dependency.
    /// </param>
    /// <param name="entityUtils">
    ///     Entity utils dependency.
    /// </param>
    /// <param name="systemUtils">
    ///     System utils dependency.
    /// </param>
    public DepotIntegrationTestsBase(IDatabaseUtils? dbUtils = null, IEntityUtils? entityUtils = null, ISystemUtils? systemUtils = null)
        : base(dbUtils ?? new DatabaseUtils(systemUtils ?? new SystemUtils()), systemUtils ?? new SystemUtils()) {

        _entityUtils = entityUtils ?? new EntityUtils(_dbUtils);

        PropertyInfo[] entityProperties = typeof(TEntity).GetProperties();
        PropertyInfo? orderableTmp = null;
        foreach (PropertyInfo propertyInfo in entityProperties) {

            Type propertyType = propertyInfo.PropertyType;

            if ((propertyType != typeof(string) && propertyType != typeof(int)) || propertyInfo.Name == nameof(IEntity.Discriminator)) {
                continue;
            }

            orderableTmp = propertyInfo;
            break;
        }

        _evaluableProperty = orderableTmp ?? typeof(TEntity).GetProperty(nameof(IEntity.Name))!; // By default if the [Entity] doesn't have a valid evaluable property will use the Name. 
    }



    /// <summary>
    ///     Tests method <see cref="IDepotCreate{TEntity}.Create(TEntity)"/>
    /// </summary>
    /// <expectation>
    ///     - A single entity gets created into database.
    ///     - Throws exception tryong to create an entity that already exists in database.
    /// </expectation>
    [Fact(DisplayName = "[Create]: Single entity creation")]
    public virtual async Task Create_Single_Success() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup 
                    TEntity sample = await Sampling(false);

                    //Act
                    TEntity storedEntity = await depot.Create(sample);

                    //Assert
                    Assert.Multiple(
                            () => Assert.True(storedEntity.Id > 0),
                            async () => {
                                await Assert.ThrowsAnyAsync<Exception>(
                                    async () => {
                                        await depot.Create(sample);
                                    }
                                );
                            }
                        );
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotCreate{TEntity}.Create(ICollection{TEntity}, bool)"/>
    /// </summary>
    /// <expectation>
    ///     - A batch of entities get created correctly into database.
    /// </expectation>
    [Fact(DisplayName = "[Create]: Batch entites creation")]
    public virtual async Task Create_Batch_Success() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup 
                    TEntity[] samples = await Sampling(3, false);

                    //Act
                    BatchOperationOutput<TEntity> qOut = await depot.Create(samples);

                    //Assert
                    Assert.Multiple(
                            () => Assert.Equal(qOut.OperationsCount, samples.Length),
                            () => Assert.True(qOut.SuccessesCount.Equals(samples.Length), qOut.FailuresCount > 0 ? qOut.Failures[0].Message : ""),
                            () => Assert.All(qOut.Successes, i => { Assert.True(i.Id > 0); })
                        );
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotRead{TEntity}.Read(long)"/>
    /// </summary>
    /// <expectation>
    ///     - Entity is read correctly from database by its Id.
    /// </expectation>
    [Fact(DisplayName = "[Read]: Single reading Entity by Id")]
    public virtual async Task Read_Single_ById_Success() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup
                    TEntity sample = await Sampling(true);

                    //Act
                    TEntity readEntity = await depot.Read(sample.Id);

                    //Assert
                    Assert.Multiple(
                            () => Assert.Equal(sample.Id, readEntity.Id),
                            () => Assert.Equal(sample.Timestamp, readEntity.Timestamp),
                            () => {
                                object? sampleEvaluableValue = _evaluableProperty.GetValue(sample);
                                object? readEvaluableValue = _evaluableProperty.GetValue(readEntity);
                                Assert.Equal(sampleEvaluableValue, readEvaluableValue);
                            }
                        );
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotRead{TEntity}.Read(long[])"/>
    /// </summary>
    /// <expectation>
    ///     - All given ids read correctly from database, returning the correct entities.
    /// </expectation>
    [Fact(DisplayName = "[Read]: Batch entity reading by Id")]
    public virtual async Task Read_Batch_ById_Sucess() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup
                    TEntity[] samples = await Sampling(20);
                    long[] sampleIds = [.. samples.Select(i => i.Id)];

                    //Act
                    BatchOperationOutput<TEntity> readEntities = await depot.Read(sampleIds);

                    //Assert
                    Assert.Multiple(
                            () => Assert.Empty(readEntities.Failures),
                            () => Assert.Equal(samples.Length, readEntities.SuccessesCount),
                            () => Assert.All(
                                readEntities.Successes,
                                (entity) => {
                                    TEntity sample = samples.First(j => j.Id == entity.Id);

                                    Assert.Equal(sample.Id, entity.Id);
                                    Assert.Equal(sample.Timestamp, entity.Timestamp);

                                    object? evaluableSampleValue = _evaluableProperty.GetValue(sample);
                                    object? evaluableEntityValue = _evaluableProperty.GetValue(entity);
                                    Assert.Equal(evaluableSampleValue, evaluableEntityValue);
                                }
                            )
                        );
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotRead{TEntity}.Read(QueryInput{TEntity, FilterQueryInput{TEntity}})"/>
    /// </summary>
    /// <expectations>
    ///     - All given query matches read correctly from database, returning the correct entities.
    ///     - Only returns the first matching entity.
    /// </expectations>
    [Fact(DisplayName = "[Read]: Batch entity reading by Query, only first match")]
    public virtual async Task Read_Batch_ByQueryFirstMatch_Success() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup
                    TEntity[] samples = await Sampling(2);
                    TEntity samplePivot = samples[0];

                    //Act
                    BatchOperationOutput<TEntity> readEntites = await depot.Read(
                            new QueryInput<TEntity, FilterQueryInput<TEntity>> {
                                Parameters = new FilterQueryInput<TEntity> {
                                    Behavior = FilteringBehaviors.First,
                                    Filter = (entity) => entity.Id == samplePivot.Id || entity.Id == samples[1].Id
                                }
                            }
                        );

                    //Assert
                    Assert.Multiple(
                            () => Assert.Empty(readEntites.Failures),
                            () => Assert.Equal(1, readEntites.SuccessesCount),
                            () => {
                                TEntity readEntity = readEntites.Successes[0];

                                Assert.Equal(samplePivot.Id, readEntity.Id);
                                Assert.Equal(samplePivot.Timestamp, readEntity.Timestamp);

                                object? evaluableSampleValue = _evaluableProperty.GetValue(samplePivot);
                                object? evaluableEntityValue = _evaluableProperty.GetValue(readEntity);
                                Assert.Equal(evaluableSampleValue, evaluableEntityValue);
                            }
                        );
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotRead{TEntity}.Read(QueryInput{TEntity, FilterQueryInput{TEntity}})"/>
    /// </summary>
    /// <expectations>
    ///     - All given query matches read correctly from database, returning the correct entities.
    ///     - Only returns the last matching entity.
    /// </expectations>
    [Fact(DisplayName = "[Read]: Batch entity reading by Query, only last match")]
    public virtual async Task Read_Batch_ByQueryLastMatch_Success() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup
                    TEntity[] samples = await Sampling(2);
                    TEntity samplePivot = samples[1];

                    //Act
                    BatchOperationOutput<TEntity> readEntites = await depot.Read(
                            new QueryInput<TEntity, FilterQueryInput<TEntity>> {
                                Parameters = new FilterQueryInput<TEntity> {
                                    Behavior = FilteringBehaviors.Last,
                                    Filter = (entity) => entity.Id == samplePivot.Id || entity.Id == samples[0].Id
                                }
                            }
                        );

                    //Assert
                    Assert.Multiple(
                            () => Assert.Empty(readEntites.Failures),
                            () => Assert.Equal(1, readEntites.SuccessesCount),
                            () => {
                                TEntity readEntity = readEntites.Successes[0];

                                Assert.Equal(samplePivot.Id, readEntity.Id);
                                Assert.Equal(samplePivot.Timestamp, readEntity.Timestamp);

                                object? evaluableSampleValue = _evaluableProperty.GetValue(samplePivot);
                                object? evaluableEntityValue = _evaluableProperty.GetValue(readEntity);
                                Assert.Equal(evaluableSampleValue, evaluableEntityValue);
                            }
                        );
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotRead{TEntity}.Read(QueryInput{TEntity, FilterQueryInput{TEntity}})"/>
    /// </summary>
    /// <expectations>
    ///     - All given query matches read correctly from database, returning the correct entities.
    ///     - Returns all matching entities.
    /// </expectations>
    [Fact(DisplayName = "[Read]: Batch entity reading by Query, all matches")]
    public virtual async Task Read_Batch_ByQueryAllMatches_Success() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup
                    TEntity[] samples = await Sampling(2);

                    //Act
                    BatchOperationOutput<TEntity> readEntites = await depot.Read(
                            new QueryInput<TEntity, FilterQueryInput<TEntity>> {
                                Parameters = new FilterQueryInput<TEntity> {
                                    Behavior = FilteringBehaviors.All,
                                    Filter = (entity) => entity.Id == samples[0].Id || entity.Id == samples[1].Id
                                }
                            }
                        );

                    //Assert
                    Assert.Multiple(
                            () => Assert.Empty(readEntites.Failures),
                            () => Assert.Equal(2, readEntites.SuccessesCount),
                            () => Assert.All(
                                    samples,
                                    (sample) => {
                                        TEntity entity = readEntites.Successes.First(i => i.Id == sample.Id);

                                        Assert.Equal(sample.Id, entity.Id);
                                        Assert.Equal(sample.Timestamp, entity.Timestamp);

                                        object? evaluableSampleValue = _evaluableProperty.GetValue(sample);
                                        object? evaluableEntityValue = _evaluableProperty.GetValue(entity);
                                        Assert.Equal(evaluableSampleValue, evaluableEntityValue);
                                    }
                                )
                        );
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotUpdate{TEntity}.Update(QueryInput{TEntity, UpdateInput{TEntity}})"/>
    /// </summary>
    /// <expectations>
    ///     - The entity doesn´t exist in the database.
    ///     - The entity is created successfully in the database.
    /// </expectations>
    [Fact(DisplayName = $"[Update]: Single entity update; Create enabled over not existing Entity")]
    public virtual async Task Update_Single_OnCreateEnabled_Success() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup
                    TEntity sample = await Sampling(false);

                    //Act
                    UpdateOutput<TEntity> updateOutput = await depot.Update(
                            new QueryInput<TEntity, UpdateInput<TEntity>> {
                                Parameters = new UpdateInput<TEntity> {
                                    Entity = sample,
                                    Create = true,
                                },
                            }
                        );

                    //Assert
                    Assert.Multiple(
                            () => Assert.Null(updateOutput.Original),
                            () => {
                                TEntity overwritten = updateOutput.Updated;

                                Assert.True(overwritten.Id > 0);
                                AssertEvaluable(sample, overwritten);
                            }
                        );
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotUpdate{TEntity}.Update(QueryInput{TEntity, UpdateInput{TEntity}})"/>.
    /// </summary>
    /// <expectation>
    ///     - Throws (<see cref="DepotError{TEntity}"/>) with event (<see cref="DepotErrorEvents.CREATE_DISABLED"/>)
    /// </expectation>
    [Fact(DisplayName = $"[Update]: Single entity update; Create disabled over not existing Entity to update")]
    public virtual async Task Update_Single_OnCreateDisabled_ErrorCreateDisabled() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup
                    TEntity sample = await Sampling(false);

                    //Assert
                    DepotError<TEntity> depotError = await Assert.ThrowsAsync<DepotError<TEntity>>(
                            async () => {
                                UpdateOutput<TEntity> updateOutput = await depot.Update(
                                    new QueryInput<TEntity, UpdateInput<TEntity>> {
                                        Parameters = new UpdateInput<TEntity> {
                                            Entity = sample,
                                        },
                                    }
                                    );
                            }
                        );
                    Assert.Equal(DepotErrorEvents.CREATE_DISABLED, depotError.Event);
                }
            );
    }

    /// <summary>
    ///     Tests method: <see cref="IDepotUpdate{TEntity}.Update(QueryInput{TEntity, UpdateInput{TEntity}})"/> 
    /// </summary>
    /// <expectations>
    ///     - Throws (<see cref="DepotError{TEntity}"/>) with event (<see cref="DepotErrorEvents.UNFOUND"/>)
    /// </expectations>
    [Fact(DisplayName = $"[Update]: Single entity update; updating an unknown Entity with Id not 0")]
    public virtual async Task Update_Single_ErrorUnfound() {
        await TestOver(
                async (depot, db, _, __) => {
                    //Setup
                    TEntity sample = await Sampling(false);
                    sample.Id = await GetEntityId(db);

                    //Assert
                    DepotError<TEntity> depotError = await Assert.ThrowsAsync<DepotError<TEntity>>(
                            async () => {
                                UpdateOutput<TEntity> updateOutput = await depot.Update(
                                    new QueryInput<TEntity, UpdateInput<TEntity>> {
                                        Parameters = new UpdateInput<TEntity> {
                                            Entity = sample,
                                        },
                                    }
                                );
                            }
                        );
                    Assert.Equal(DepotErrorEvents.UNFOUND, depotError.Event);
                }
            );
    }

    /// <summary>
    ///     Tests method: <see cref="IDepotUpdate{TEntity}.Update(QueryInput{TEntity, UpdateInput{TEntity}})"/>
    /// </summary>
    /// <expectations>
    ///     - An Entity gets updated correctly in the database, overwriting its values.
    /// </expectations>
    [Fact(DisplayName = $"[Update]: Single entity update, correctly updates an entity values")]
    public abstract Task Update_Single_Success();

    /// <summary>
    ///     Tests method <see cref="IDepotDelete{TEntity}.Delete(long)"/> 
    /// </summary>
    /// <expectations>
    ///     - Throws error (<see cref="DepotError{TEntity}"/>) with event (<see cref="DepotErrorEvents.UNFOUND"/>).
    /// </expectations>
    [Fact(DisplayName = $"[Delete]: Single entity delete; deleting unexisting Entity by Id")]
    public virtual async Task Delete_Single_ById_ErrorUnfound() {
        await TestOver(
                async (depot, db, __, ___) => {
                    //Setup
                    long unexistingId = await GetEntityId(db, true);

                    //Assert
                    DepotError<TEntity> depotException = await Assert.ThrowsAsync<DepotError<TEntity>>(
                            async () => {
                                await depot.Delete(unexistingId);
                            }
                        );
                    Assert.Equal(DepotErrorEvents.UNFOUND, depotException.Event);
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotDelete{TEntity}.Delete(long)"/> 
    /// </summary>
    /// <expectation>
    ///     - Entity gets deleted by its Id.
    /// </expectation>
    [Fact(DisplayName = $"[Delete]: Single ntity delete by (Id)")]
    public virtual async Task Delete_Single_ById_Success() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup
                    TEntity entity = await Sampling(true);

                    //Act
                    await depot.Delete(entity.Id);

                    //Assert
                    List<TEntity> searchedEntity = await SearchEntities([entity]);
                    Assert.Empty(searchedEntity);
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotDelete{TEntity}.Delete(QueryInput{TEntity, FilterQueryInput{TEntity}})"/> 
    /// </summary>
    /// <expectations>
    ///     - Correctly deletes all entities matching the given query.
    /// </expectations>
    [Fact(DisplayName = $"[Delete]: Batch entities delete by (Query)")]
    public virtual async Task Delete_Batch_ByQuery_Success() {
        await TestOver(
                async (depot, db, __, ___) => {
                    //Setup
                    TEntity entity = (await Sampling(10))[0];

                    //Act
                    BatchOperationOutput<TEntity> deleteOutput = await depot.Delete(
                            new QueryInput<TEntity, FilterQueryInput<TEntity>>() {
                                Parameters = new FilterQueryInput<TEntity> {
                                    Filter = (entityB) => entityB.Id == entity.Id,
                                }
                            }
                        );

                    //Assert
                    List<TEntity> searchedEntity = await SearchEntities([entity]);

                    Assert.Multiple(
                            () => Assert.Empty(searchedEntity),
                            () => Assert.False(deleteOutput.Failed),
                            () => Assert.Empty(deleteOutput.Failures),
                            () => Assert.NotEmpty(deleteOutput.Successes),
                            () => {
                                TEntity deletedEntity = deleteOutput.Successes[0];

                                Assert.Equal(entity.Id, deletedEntity.Id);
                            },
                            () => {
                                Assert.Null(
                                        db.Set<TEntity>().Find(entity.Id)
                                    );
                            }
                        );
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotView{TEntity}.View(QueryInput{TEntity, ViewInput{TEntity}})"/>
    /// </summary>
    /// <expectations>
    ///     - Calculates correctly an Entity view.
    /// </expectations>
    [Fact(DisplayName = "[View]: Simple view calculation")]
    public virtual async Task View_Scucess() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup
                    const int viewPage = 1;
                    await Sampling(30);

                    //Act
                    ViewOutput<TEntity> viewOutput = await depot.View(
                            new QueryInput<TEntity, ViewInput<TEntity>> {
                                Parameters = new() {
                                    Retroactive = false,
                                    Range = 20,
                                    Page = viewPage,
                                }
                            }
                        );

                    //Assert
                    Assert.Multiple(
                            () => Assert.True(viewOutput.Pages > 1),
                            () => Assert.True(viewOutput.Length > 0),
                            () => Assert.Equal(viewPage, viewOutput.Page),
                            () => Assert.Equal(viewOutput.Length, viewOutput.Entities.Length)
                        );
                }
            );
    }

    /// <summary>
    ///     Test method <see cref="IDepotView{TEntity}.View(QueryInput{TEntity, ViewInput{TEntity}})"/>
    /// </summary>
    /// <expectations>
    ///     - Calculates correctly an Entity view on a specific page.
    /// </expectations>
    [Fact(DisplayName = "[View]: Simple view calculation on specific page")]
    public virtual async Task View_OnSpecificPage_Sucess() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup
                    const int viewPage = 2;
                    await Sampling(30);

                    //Act
                    ViewOutput<TEntity> viewOutput = await depot.View(
                           new QueryInput<TEntity, ViewInput<TEntity>> {
                               Parameters = new ViewInput<TEntity> {
                                   Retroactive = false,
                                   Range = 20,
                                   Page = viewPage,
                               }
                           }
                       );

                    //Assert
                    Assert.Multiple(
                            () => Assert.True(viewOutput.Pages > 1),
                            () => Assert.True(viewOutput.Length > 0),
                            () => Assert.Equal(viewPage, viewOutput.Page),
                            () => Assert.Equal(viewOutput.Length, viewOutput.Entities.Length)
                        );
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotView{TEntity}.View(QueryInput{TEntity, ViewInput{TEntity}})"/>
    /// </summary>
    /// <expectations>
    ///     - Generates correctly an Entity view.
    ///     - Orders the view entities by Name in descending order.
    /// </expectations>
    [Fact(DisplayName = $"[View]: View entity generation with specific property ordering.")]
    public virtual async Task View_OnOrdering_Success() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup
                    await Sampling(20);

                    //Act 
                    ViewOutput<TEntity> orderedViewOutput = await depot.View(
                            new QueryInput<TEntity, ViewInput<TEntity>> {
                                Parameters = new() {
                                    Page = 1,
                                    Range = 20,
                                    Retroactive = false,
                                    Orderings = [
                                        new ViewOrdering {
                                            Property = _evaluableProperty.Name,
                                            Ordering = ViewOrderings.Descending,
                                        },
                                    ],
                                },
                            }
                       );

                    //Assert
                    IEnumerable<TEntity> orderedReferenceRecords = orderedViewOutput.Entities.Cast<TEntity>();
                    {
                        Type setType = typeof(TEntity);
                        ParameterExpression parameterExpression = Expression.Parameter(setType, $"X0");

                        MemberExpression memberExpression = Expression.MakeMemberAccess(parameterExpression, _evaluableProperty);
                        UnaryExpression translationExpression = Expression.Convert(memberExpression, typeof(object));
                        Expression<Func<TEntity, object>> orderingExpression = Expression.Lambda<Func<TEntity, object>>(translationExpression, parameterExpression);

                        IQueryable<TEntity> sorted = orderedReferenceRecords.AsQueryable();
                        sorted = sorted.OrderByDescending(orderingExpression);
                        orderedReferenceRecords = [.. sorted];
                    }
                    for (int i = 0; i < orderedReferenceRecords.Count(); i++) {
                        TEntity expected = orderedReferenceRecords.ElementAt(i);
                        TEntity actual = orderedViewOutput.Entities[i];

                        Assert.Equal(_evaluableProperty.GetValue(expected), _evaluableProperty.GetValue(actual));
                    }
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotView{TEntity}.View(QueryInput{TEntity, ViewInput{TEntity}})"/>
    /// </summary>
    /// <expectations>
    ///     - Correctly generates a view of entities.
    ///     - View entities are filtered correctly by date.
    /// </expectations>
    [Fact(DisplayName = "[View]: View entity generation using date filter")]
    public virtual async Task View_DateFiltered_Success() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup
                    TEntity[] samples = await Sampling(20);
                    DateTime filterRef = samples[0].Timestamp;

                    //Act
                    ViewOutput<TEntity> viewOutput = await depot.View(
                            new QueryInput<TEntity, ViewInput<TEntity>> {
                                Parameters = new() {
                                    Page = 1,
                                    Range = 20,
                                    Retroactive = false,
                                    Filters = [
                                        new ViewFilterDate<TEntity> {
                                            From = filterRef,
                                        },
                                    ],
                                },
                            }
                        );

                    //Assert
                    Assert.All(
                            viewOutput.Entities,
                            (i) => {
                                Assert.True(DateTime.Compare(i.Timestamp, filterRef) >= 0);
                            }
                        );
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotView{TEntity}.View(QueryInput{TEntity, ViewInput{TEntity}})"/>
    /// </summary>
    /// <expectations>
    ///     - Correctly generates a view of entities.
    ///     - View entities are filtered correctly by property value with Contains operator.
    /// </expectations>
    [Fact(DisplayName = "[View]: View entity generation using property filter with (CONTAINS) operator")]
    public virtual async Task View_ProeprtyFilteredByContains_Success() {
        if (_evaluableProperty.PropertyType != typeof(string)) {
            throw SkipException.ForSkip("This assertion is only available for entities that have an evaluable string property since CONTAINS method is currently only supported to filter string type properties.");
        }

        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup
                    TEntity sampleEntity = await Sampling(true);
                    object? sampleValue = _evaluableProperty.GetValue(sampleEntity);

                    //Act
                    ViewOutput<TEntity> qOut = await depot.View(
                            new QueryInput<TEntity, ViewInput<TEntity>> {
                                Parameters = new() {
                                    Retroactive = false,
                                    Range = 20,
                                    Page = 1,
                                    Filters = [
                                        new ViewFilterProperty<TEntity> {
                                                    Operator = ViewFilterOperators.CONTAINS,
                                                    Property = _evaluableProperty.Name,
                                                    Value = sampleValue,
                                                }
                                    ],
                                }
                            }
                        );

                    //Assert
                    Assert.All(
                            qOut.Entities,
                            (i) => {
                                object? value = _evaluableProperty.GetValue(i);

                                Assert.Equal(sampleValue, value);
                            }
                        );
                }
            );
    }

    /// <summary>
    ///     Tests method <see cref="IDepotView{TEntity}.View(QueryInput{TEntity, ViewInput{TEntity}})"/>
    /// </summary>
    /// <expectations>
    ///     - Correctly generates a view of entities.
    ///     - View entities are filtered correctly by logical operation OR.
    /// </expectations>
    [Fact(DisplayName = "[View]: View entity generation using filter logical (OR) operator")]
    public virtual async Task View_LogicalFilteredByOr_Success() {
        if (_evaluableProperty.PropertyType != typeof(string)) {
            throw SkipException.ForSkip("This assertion is only available for entities that have an evaluable string property since CONTAINS method is currently only supported to filter string type properties.");
        }

        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup
                    TEntity[] entities = await Sampling(2);

                    List<object?> possibleValues = [];
                    List<IViewFilter<TEntity>> filters = [];

                    foreach (TEntity entity in entities) {
                        object? sampleValue = _evaluableProperty.GetValue(entity);
                        filters.Add(
                                new ViewFilterProperty<TEntity> {
                                    Operator = ViewFilterOperators.CONTAINS,
                                    Property = _evaluableProperty.Name,
                                    Value = sampleValue,
                                }
                            );
                        possibleValues.Add(sampleValue);
                    }

                    //Act
                    ViewOutput<TEntity> viewOutput = await depot.View(
                            new QueryInput<TEntity, ViewInput<TEntity>> {
                                Parameters = new() {
                                    Retroactive = false,
                                    Range = 20,
                                    Page = 1,
                                    Filters = [
                                        new ViewFilterLogical<TEntity>{
                                            Operator = ViewFilterLogicalOperators.OR,
                                            Filters = [..filters],
                                        },
                                    ],
                                }
                            }
                        );

                    //Assert
                    Assert.All(
                            viewOutput.Entities,
                            (i) => {
                                object? actualValue = _evaluableProperty.GetValue(i);
                                Assert.Contains(actualValue, possibleValues);
                            }
                        );
                }
            );
    }


    /// <summary>
    ///     Creates a <typeparamref name="TEntity"/> instance for testing sampling.
    /// </summary>
    /// <param name="entropy">
    ///     Random string to generate values entropy.
    /// </param>
    /// <returns>
    ///     Object instance.
    /// </returns>
    protected abstract Task<TEntity> EntityFactory(string entropy);

    /// <summary>
    ///     Runs given <paramref name="testExecution"/> for depot testing scope, loading testing managers, dependencies and required handlers.
    /// </summary>
    /// <param name="testExecution">
    ///     Test execution.
    /// </param>
    protected void TestOver(Action<TDepot, TDatabase, DatabaseTestingMetadata, ITestingDisposer> testExecution) {
        TestOver(
                testingData => {
                    //Setup testing manager.
                    DatabaseFactory[] dbFactories = [
                            () => CreateDatabase(testingData),
                            ..testingData.CrossedDatabases.Select<DatabaseTestingMetadata, DatabaseFactory>(
                                    crossedDb => () => CreateDatabase(crossedDb)
                                )
                        ];

                    ITestingDisposer testingDisposer = new TestingDisposer(dbFactories);
                    StoreManager = new TestingStoreManager(_entityUtils, testingDisposer, dbFactories);

                    TDatabase db = CreateDatabase(testingData);
                    TDepot depot = (TDepot)Activator.CreateInstance(typeof(TDepot), db, _entityUtils, testingDisposer)!;

                    testExecution(depot, db, testingData, testingDisposer);

                    // Disposing test execution.
                    testingDisposer.Dispose();
                }
            );
    }

    /// <summary>
    ///     Asserts evaluable properties from the Entity, used on Update operations since some property types are not evaluable.
    /// </summary>
    /// <param name="expected">
    ///     The expected entity instance values.
    /// </param>
    /// <param name="actual">
    ///     The actual entity instance values.
    /// </param>
    protected void AssertEvaluable(TEntity expected, TEntity actual) {
        object? sampleEvaluableValue = _evaluableProperty.GetValue(expected);
        object? overwrittenEvaluableValue = _evaluableProperty.GetValue(actual);

        Assert.Equal(sampleEvaluableValue, overwrittenEvaluableValue);
    }

    /// <summary>
    ///     Looks into the database for a random <see cref="IEntity.Id"/> that hasn't been used yet.
    /// </summary>
    /// <param name="database">
    ///     Database instance to look for Id.
    /// </param>
    /// <param name="noStored">
    ///     Wheter the generator should verify the generated <see cref="IEntity.Id"/> isn't used
    ///     for a stored <typeparamref name="TEntity"/> yet.
    /// </param>
    /// <returns>
    ///     A valid random value for <see cref="IEntity.Id"/>
    /// </returns>
    protected async Task<long> GetEntityId(TDatabase database, bool noStored = false) {
        Random random = new();

        // Generate two 32-bit random integers
        int high = random.Next(int.MinValue, int.MaxValue);
        int low = random.Next(int.MinValue, int.MaxValue);

        // Combine them into a long value
        long randomLong = (((long)high << 32) | (uint)low) & long.MaxValue;
        if (!noStored) {
            return randomLong;
        }

        bool iteratorLock;
        do {
            iteratorLock = await database.Set<TEntity>().FindAsync(randomLong) is not null;
        } while (iteratorLock);

        return randomLong;
    }

    /// <summary>
    ///     Runs given <paramref name="testExecution"/> for depot testing scope, loading testing managers, dependencies and required handlers.
    /// </summary>
    /// <param name="testExecution">
    ///     Test execution.
    /// </param>
    protected async Task TestOver(Func<TDepot, TDatabase, DatabaseTestingMetadata, ITestingDisposer, Task> testExecution) {
        await TestOver(
                async testingData => {
                    //Setup testing manager.
                    DatabaseFactory[] dbFactories = [
                            () => CreateDatabase(testingData),
                            ..testingData.CrossedDatabases.Select<DatabaseTestingMetadata, DatabaseFactory>(
                                    crossedDb => () => CreateDatabase(crossedDb)
                                )
                        ];

                    ITestingDisposer testingDisposer = new TestingDisposer(dbFactories);
                    StoreManager = new TestingStoreManager(_entityUtils, testingDisposer, dbFactories);

                    TDatabase db = CreateDatabase(testingData);
                    TDepot depot = (TDepot)Activator.CreateInstance(typeof(TDepot), db, _entityUtils, testingDisposer)!;

                    await testExecution(depot, db, testingData, testingDisposer);

                    // Disposing test execution.
                    testingDisposer.Dispose();
                }
            );
    }

    /// <inheritdoc cref="TestingStoreManager.Get{TEntity2}(TEntity2[])"/>
    protected async Task<List<TEntity2>> SearchEntities<TEntity2>(TEntity2[] entities)
        where TEntity2 : class, IEntity, new() {

        return await SafeStoreManager.Get(entities);
    }

    /// <summary>
    ///     Creates a new <typeparamref name="TEntity"/> sample instance for testing purposes.
    /// </summary>
    /// <param name="store">
    ///     Whether the sample is meant to be stored in live database, for integration testing purposes.
    /// </param>
    /// <returns> 
    ///     Sample instance.
    /// </returns>
    protected async Task<TEntity> Sampling(bool store = true) {
        TEntity sample = await TestingStoreManager.RunEntityFactory(EntityFactory);

        if (!store)
            return sample;

        return await SafeStoreManager.Store(sample);
    }

    /// <summary>
    ///     Creates a new <typeparamref name="TEntity"/> sample instance for testing purposes.
    /// </summary>
    /// <param name="entityFactory">
    ///     Entity factory to sample.
    /// </param>
    /// <param name="store">
    ///     Whether the sample is meant to be stored in live database, for integration testing purposes.
    /// </param>
    /// <returns> 
    ///     Sample instance.
    /// </returns>
    protected async Task<TEntity2> Sampling<TEntity2>(Func<string, Task<TEntity2>> entityFactory, bool store = true)
        where TEntity2 : class, IEntity {
        TEntity2 sample = await TestingStoreManager.RunEntityFactory(entityFactory);

        if (!store)
            return sample;

        return await SafeStoreManager.Store(sample);
    }

    /// <summary>
    ///     Creates a batch of new <typeparamref name="TEntity"/> sample instances for testing purposes.
    /// </summary>
    /// <param name="count">
    ///     Quantity of samples to create.
    /// </param>
    /// <param name="store">
    ///     Whether the samples is meant to be stored in live database, for integration testing purposes.
    /// </param>
    /// <returns> 
    ///     Sample instances.
    /// </returns>
    protected async Task<TEntity[]> Sampling(int count = 1, bool store = true) {

        List<TEntity> samples = [];
        for (int pointer = 0; pointer < count; pointer++) {
            samples.Add(
                    await Sampling(store)
                );
        }

        return [.. samples];
    }
}
