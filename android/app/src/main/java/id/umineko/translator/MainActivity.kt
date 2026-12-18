package id.umineko.translator

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.remember
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.rememberNavController
import id.umineko.translator.data.GitHubClient
import id.umineko.translator.data.ProjectStore
import id.umineko.translator.data.TokenStore
import id.umineko.translator.ui.AppState
import id.umineko.translator.ui.EditorScreen
import id.umineko.translator.ui.EpisodeListScreen
import id.umineko.translator.ui.FileChunksScreen
import id.umineko.translator.ui.FileListScreen
import id.umineko.translator.ui.LoginScreen
import id.umineko.translator.ui.ReviewScreen
import id.umineko.translator.ui.SettingsScreen

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        val tokenStore = TokenStore(this)
        val github = GitHubClient(tokenStore, BuildConfig.GITHUB_CLIENT_ID)
        val state = AppState(tokenStore, github, ProjectStore(this))
        setContent {
            MaterialTheme { AppNav(state) }
        }
    }
}

@Composable
private fun AppNav(state: AppState) {
    val nav = rememberNavController()
    val start = if (state.tokenStore.hasToken()) "episodes" else "login"
    NavHost(navController = nav, startDestination = start) {
        composable("login") {
            LoginScreen(state) {
                // If a local SAF packet was opened, go straight to editor; else episode list.
                if (state.packet != null && state.packetRelpath.startsWith("local/")) nav.navigate("editor")
                else {
                    nav.navigate("episodes") { popUpTo("login") { inclusive = true } }
                    state.io { state.tasks = state.github.getTasksYaml() }
                }
            }
        }
        composable("episodes") {
            EpisodeListScreen(state,
                onEpisode = { ep -> nav.navigate("files/$ep") },
                onSettings = { nav.navigate("settings") })
        }
        composable("files/{episode}") { back ->
            val ep = back.arguments?.getString("episode") ?: ""
            FileListScreen(state, ep, onBack = { nav.popBackStack() },
                onFile = { file, task ->
                    state.taskEntry = task
                    nav.navigate("chunks/$ep/${UriEncode.encode(file)}")
                })
        }
        composable("chunks/{episode}/{file}") { back ->
            val ep = back.arguments?.getString("episode") ?: ""
            val file = UriEncode.decode(back.arguments?.getString("file") ?: "")
            FileChunksScreen(state, ep, file, onBack = { nav.popBackStack() }) { rel, task ->
                state.openPacket(rel, task) { nav.navigate("editor") }
            }
        }
        composable("editor") {
            EditorScreen(state, onReview = { nav.navigate("review") }, onBack = { nav.popBackStack() })
        }
        composable("review") {
            ReviewScreen(state, onBack = { nav.popBackStack() })
        }
        composable("settings") {
            SettingsScreen(state, onBack = { nav.popBackStack() })
        }
    }
    remember(state) { state.loggedIn }
}

private object UriEncode {
    fun encode(s: String): String = java.net.URLEncoder.encode(s, "UTF-8").replace("+", "%20")
        .replace("%2F", "_SLASH_")
    fun decode(s: String): String = java.net.URLDecoder.decode(s.replace("_SLASH_", "%2F"), "UTF-8")
}
