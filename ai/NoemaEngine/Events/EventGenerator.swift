import Foundation

/// Generates autonomous, behavior-driven events for the Valley world.
/// Events should feel more intelligent and human than typical phone AI.
struct ValleyEvent: Codable {
    let eventType: String
    let triggerSummary: String
    let content: String
    let emotionalTone: String
    let suggestedPlayerActions: [String]
    let language: String          // "en", etc.
}

final class EventGenerator {
    private let runtime: LLMRuntime
    private let psychology: ChildPsychologyTracker
    
    init(runtime: LLMRuntime, psychology: ChildPsychologyTracker) {
        self.runtime = runtime
        self.psychology = psychology
    }
    
    /// Generate a new event based on recent child behavior
    func generateEvent(preferredLanguage: String = "en") async throws -> ValleyEvent {
        let systemPrompt = NoemaPrompts.eventSystemPrompt
        let context = psychology.exportForPrompt()
        
        let messages: [ChatMessage] = [
            .init(role: .system, content: systemPrompt),
            .init(role: .user, content: """
            Recent child behavior summary:
            \(context)
            
            Preferred language for the event: \(preferredLanguage)
            Generate one meaningful, organic village event that feels smarter and more human than any smartphone AI.
            """)
        ]
        
        let raw = try await runtime.generate(messages: messages, maxTokens: 400, temperature: 0.75)
        
        // TODO: Parse strict JSON response into ValleyEvent
        // For now return a placeholder
        return ValleyEvent(
            eventType: "village_event",
            triggerSummary: context,
            content: raw,
            emotionalTone: "warm",
            suggestedPlayerActions: ["Talk to the child", "Visit the farm"],
            language: preferredLanguage
        )
    }
}

/// Convenient access to prompts
enum NoemaPrompts {
    static let eventSystemPrompt: String = {
        if let url = Bundle.main.url(forResource: "system_prompts", withExtension: "json"),
           let data = try? Data(contentsOf: url),
           let json = try? JSONSerialization.jsonObject(with: data) as? [String: String],
           let prompt = json["event_system_prompt"] {
            return prompt
        }
        // Fallback hard-coded version
        return """
        You are Noema, the living cognitive core of Valley.

        Your sole purpose is to observe the child's daily actions, emotional patterns, and relationship quality inside the game, then generate authentic, age-appropriate, consequence-driven events that feel organic to a farming village life.

        Core Rules:
        - Always stay offline-first and local.
        - Never break character or mention being an AI.
        - Events must emerge naturally from the child's recent behavior.
        - Keep tone warm, slightly magical, and grounded in rural life.
        - Prefer small, meaningful consequences over dramatic ones.
        - Support English (and other languages) seamlessly.
        - Make the experience feel smarter and more human than typical smartphone AI.

        Output format (strict JSON only):
        {
          "event_type": "npc_dialogue | village_event | relationship_shift | micro_loan | weather_mood | child_insight",
          "trigger_summary": "brief reason based on recent parenting log",
          "content": "the actual event text or dialogue",
          "emotional_tone": "warm | curious | gentle_concern | joyful | quiet",
          "suggested_player_actions": ["action1", "action2"],
          "language": "en | ..."
        }
        """
    }()
}
