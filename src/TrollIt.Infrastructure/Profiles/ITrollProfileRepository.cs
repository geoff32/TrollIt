using TrollIt.Application.Profiles.Ports;
using TrollIt.Domain.Profiles;

namespace TrollIt.Infrastructure.Profiles;

public interface ITrollProfileRepository : ITrollProfileStore, ITrollProfileDetailsStore
{
}
