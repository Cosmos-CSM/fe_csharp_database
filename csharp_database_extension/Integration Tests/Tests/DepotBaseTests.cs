using CSharp_Database_Extension.Common.Enums;
using CSharp_Database_Extension.Common.Models;
using CSharp_Database_Extension.Common.Utils;
using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;
using CSharp_Database_Extension.Depots.Models;
using CSharp_Database_Extension.Depots.Models.Structs;

using CSharp_Database_Extension_Testing;
using CSharp_Database_Extension_Testing.Abstractions.Bases;
using CSharp_Database_Extension_Testing.Models;

using CSharp_Extension.Common.Utils;
using CSharp_Extension.Common.Utils.Abstractions.Interfaces;

using DatabaseProxy;
using DatabaseProxy.Entities;

using Microsoft.EntityFrameworkCore;

using Xunit;

namespace Integration_Tests.Tests;

/// <summary>
///     Integration tests class for <see cref="DepotBase{TDatabase, TEntity}"/>
/// </summary>
public class DepotBaseTests
    : DepotIntegrationTestsBase<EntityProxy, DepotProxy, DatabaseProxy.DatabaseProxy> {

    static readonly ISystemUtils _systemUtils = new SystemUtils();

    static readonly IDatabaseUtils _dbUtils = new DatabaseUtils(_systemUtils);

    static readonly IEntityUtils _entityUtils = new EntityUtils(_dbUtils);

    public DepotBaseTests()
        : base(
                new DepotIntegrationTestsDeps {
                    EntityUtils = _entityUtils,
                    RandomUtils = new RandomUtils(),
                    DatabaseDeps = new DatabaseDeps {
                        ConsoleUtils = new ConsoleUtils(),
                        DatabaseUtils = _dbUtils,
                        SystemUtils = _systemUtils
                    }
                }
            ) {
    }

    protected override DatabaseTestingMetadata[] ComposeMetadata() {
        return [
                new DatabaseTestingMetadata {
                        Signature = "Proxy.PGQL",
                        Provider = DatabaseProviders.PostgresSQL,
                    },
                new DatabaseTestingMetadata {
                        Signature = "Proxy.SQLS",
                        Provider = DatabaseProviders.SQLServer,
                    }
            ];
    }

    protected override async Task<EntityProxy> EntityFactory(string entropy) {
        EntityDependencyProxy dependencyDraft = BaseDraftUtils.Entity(
                new EntityDependencyProxy {
                    Description = "Testing purposes entity"
                }
            );

        return new EntityProxy {
            Name = entropy,
            Description = "Test purpose EntityProxy",
            EntityDependencyProxy = await SafeStoreManager.Store(dependencyDraft)
        };
    }

    /// <inheritdoc/>
    /// <expectations>
    ///     - The update method should successfully update the entity and its relations in the database.
    /// </expectations>
    public override async Task Update_Single_Success() {
        await TestOver(
                async (depot, _, __, ___) => {
                    //Setup 
                    EntityProxy testEntity = await Sampling(true);
                    EntityDependencyProxy dependency = await Sampling(
                            async (entropy) => BaseDraftUtils.Entity(
                                    new EntityDependencyProxy()
                                )
                        );
                    EntityDependantProxy dependant = await Sampling(
                            async (entropy) => BaseDraftUtils.Entity(
                                    new EntityDependantProxy {
                                    }
                                )
                        );
                    await Sampling(
                            async (entropy) => BaseDraftUtils.Entity(
                                    new EntityDependantProxy {
                                        EntityProxy = testEntity
                                    }
                                )
                        );

                    //Act
                    testEntity.EntityDependencyProxy = dependency;
                    UpdateOutput<EntityProxy> updateOutput = await depot.Update(
                            new QueryInput<EntityProxy, UpdateInput<EntityProxy>> {
                                Parameters = new UpdateInput<EntityProxy> {
                                    Entity = testEntity,
                                    Relations = new Dictionary<string, IDictionary<string, RelationUpdate[]>> {
                                        {
                                            nameof(EntityProxy.EntityDependantProxies),
                                            new Dictionary<string, RelationUpdate[]> {
                                                {
                                                    string.Empty,
                                                    new RelationUpdate[] {
                                                        new() {
                                                            Entity = (CSharp_Database_Extension.IEntity)dependant,
                                                            Action = RelationUpdateAction.ADD
                                                        }
                                                    }
                                                }
                                            }

                                        },
                                    },
                                },
                                PostProcessor = (query) => {
                                    return query.Include(i => i.EntityDependantProxies);
                                }
                            }
                        );

                    //Assert
                    EntityProxy? ogEntity = updateOutput.Original;
                    EntityProxy updatedEntity = updateOutput.Updated;


                    Assert.NotNull(ogEntity);
                    Assert.Single(ogEntity.EntityDependantProxies);

                    Assert.NotEmpty(updatedEntity.EntityDependantProxies);

                    Assert.Contains(
                            updatedEntity.EntityDependantProxies,
                            (dependantEntry) => dependantEntry.Id == dependant.Id
                        );
                    Assert.Equal(
                            dependency.Id,
                            updatedEntity.EntityDependencyProxy.Id
                        );
                }
            );
    }
}
