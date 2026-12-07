import Foundation

/// Handles dynamic, multilingual NPC conversations that feel alive and context-aware.
final class NPCDialogueSystem {
    private let runtime: LLMRuntime
    private let psychology: ChildPsychologyTracker
    
    init(runtime: LLMRuntime, psychology: ChildPsychologyTracker) {
        self.runtime = runtime
        self.psychology = psychology
    }
    
    /// Generate a natural reply from an NPC
    func generateReply(
        npcName: String,
        npcPersonality: String,
        playerMessage: String,
        preferredLanguage: String = "en"
    ) async throws -> String {
        let climate = psychology.currentClimate()
        let summary = psychology.recentSummary(days: 2)
        
        let system = """
        You are \(npcName), a living villager in Valley.
        Personality: \(npcPersonality)
        
        Current emotional climate of the child: \(climate)
        Recent patterns: \(summary)
        
        Rules:
        - Speak naturally in \(preferredLanguage).
        - React with subtle warmth and rural wisdom.
        - Never sound like a chatbot or mention AI.
        - Make the conversation feel more human and present than any smartphone assistant.
        - Keep responses concise but emotionally resonant.
        """
        
        let messages: [ChatMessage] = [
            .init(role: .system, content: system),
            .init(role: .user, content: playerMessage)
        ]
        
        return try await runtime.generate(messages: messages, maxTokens: 180, temperature: 0.8)
    }
}
