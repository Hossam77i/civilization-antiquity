using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Presentation.Commands
{
    /// <summary>
    /// Immutable command contract issued by player UI or AI agent.
    /// Commands are the ONLY sanctioned mechanism for mutating authoritative simulation state.
    /// </summary>
    public interface ISimulationCommand
    {
        uint CommandId { get; }
        uint PlayerId { get; }
        uint KingdomId { get; }
        HistoricalDate IssuedDate { get; }
        CommandCategory Category { get; }
        string ActionName { get; }
    }

    /// <summary>
    /// Structured result returned from command validation and execution.
    /// Never fails silently; always explains WHY an action succeeded or was rejected.
    /// </summary>
    public sealed class CommandResult
    {
        public uint CommandId { get; init; }
        public CommandStatus Status { get; init; }
        public bool IsSuccess => Status == CommandStatus.Success;
        public string Message { get; init; }
        public IReadOnlyList<string> MissingRequirements { get; init; }
        public uint ProducedEventId { get; init; }

        public static CommandResult Succeeded(uint commandId, string message, uint eventId = 0)
        {
            return new CommandResult
            {
                CommandId = commandId,
                Status = CommandStatus.Success,
                Message = message,
                MissingRequirements = Array.Empty<string>(),
                ProducedEventId = eventId
            };
        }

        public static CommandResult Failed(uint commandId, CommandStatus status, string message, IReadOnlyList<string> missing = null)
        {
            return new CommandResult
            {
                CommandId = commandId,
                Status = status,
                Message = message,
                MissingRequirements = missing ?? Array.Empty<string>(),
                ProducedEventId = 0
            };
        }
    }
}
