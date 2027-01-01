import org.jetbrains.kotlin.gradle.dsl.JvmTarget
import java.util.zip.ZipFile

// Agente: Kotlin/JVM sin dependencias de Android en tiempo de compilación (ADR 0009).
// Se prueba en la JVM con JUnit 5 y se convierte a DEX con d8 para correr con app_process.
plugins {
    alias(libs.plugins.kotlin.jvm)
    alias(libs.plugins.kover)
    alias(libs.plugins.ktlint)
}

java {
    sourceCompatibility = JavaVersion.VERSION_17
    targetCompatibility = JavaVersion.VERSION_17
}

kotlin {
    compilerOptions {
        jvmTarget = JvmTarget.JVM_17
        allWarningsAsErrors = true
    }
}

dependencies {
    testImplementation(platform(libs.junit.bom))
    testImplementation(libs.junit.jupiter)
    testImplementation(libs.junit.jupiter.params)
    testImplementation(libs.assertj.core)
    testImplementation(libs.org.json)
    testRuntimeOnly(libs.junit.platform.launcher)
}

tasks.test {
    useJUnitPlatform()
    testLogging {
        events("failed")
        exceptionFormat = org.gradle.api.tasks.testing.logging.TestExceptionFormat.FULL
    }
}

// Cobertura mínima de la lógica del agente: 80 % de líneas (RNF-9).
// Se excluye solo el código que necesita un Android de verdad (/dev/uhid, el socket local y los main);
// eso se prueba en los equipos con docs/prototipo-uhid.md, docs/pruebas-hito1.md y docs/probar-hito3.md.
kover {
    reports {
        filters {
            excludes {
                classes(
                    "dev.brinquito.agente.Main",
                    "dev.brinquito.agente.uhid.UhidDevice*",
                    "dev.brinquito.agente.servidor.MouseUhid*",
                    "dev.brinquito.agente.servidor.DispositivoUhid*",
                    "dev.brinquito.agente.servidor.TecladoUhid*",
                    "dev.brinquito.agente.servidor.SocketLocal*",
                    "dev.brinquito.agente.prototipo.PruebaUhid*",
                    "dev.brinquito.agente.prototipo.PruebaTeclado",
                    "dev.brinquito.agente.prototipo.PruebaTeclado\$*",
                    "dev.brinquito.agente.prototipo.PruebaPortapapeles",
                    "dev.brinquito.agente.prototipo.PruebaPortapapeles\$*",
                    "dev.brinquito.agente.portapapeles.PortapapelesAndroid*",
                )
            }
        }
        verify {
            rule {
                minBound(80)
            }
        }
    }
}

ktlint {
    version.set(libs.versions.ktlint)
}

// ---------------------------------------------------------------------------------------------
// agenteJar: brinquito-agente.jar con classes.dex, listo para `app_process` (design.md §5.1, T0.4).
// d8 viene de las build-tools del Android SDK (ANDROID_HOME o local.properties). El CI de GitHub
// ya lo tiene instalado; para probar el agente no hace falta compilarlo: basta el artefacto del CI.
// ---------------------------------------------------------------------------------------------
fun androidSdk(): File? {
    val local = rootProject.file("local.properties")
    val desdeLocal =
        if (local.exists()) {
            local
                .readLines()
                .firstOrNull { it.startsWith("sdk.dir=") }
                ?.substringAfter("=")
                ?.replace("\\:", ":")
        } else {
            null
        }
    return listOfNotNull(desdeLocal, System.getenv("ANDROID_HOME"), System.getenv("ANDROID_SDK_ROOT"))
        .map(::File)
        .firstOrNull { it.isDirectory }
}

/** La versión estable más alta de [dir] (ignora betas y candidatas, como "android-38.0-beta1" o "37.0.0-rc1"). */
fun versionMasAlta(
    dir: File,
    estable: Regex,
): File? =
    dir
        .listFiles()
        ?.filter { it.isDirectory && estable.matches(it.name) }
        ?.maxByOrNull { f -> Regex("\\d+").findAll(f.name).map { it.value.toLong() }.fold(0L) { acc, n -> acc * 1000 + n } }

tasks.register<JavaExec>("agenteJar") {
    group = "build"
    description = "Genera build/libs/brinquito-agente.jar (con classes.dex) para correr con app_process."
    dependsOn(tasks.named("jar"))

    val clases = tasks.named<Jar>("jar").flatMap { it.archiveFile }
    val dependencias = configurations.runtimeClasspath
    val salida = layout.buildDirectory.file("libs/brinquito-agente.jar")
    inputs.file(clases)
    inputs.files(dependencias)
    outputs.file(salida)

    doFirst {
        val sdk =
            androidSdk() ?: throw GradleException(
                "No encontré el Android SDK. Define ANDROID_HOME o sdk.dir en agente/local.properties " +
                    "(o descarga el artefacto brinquito-agente del CI).",
            )
        val buildTools =
            versionMasAlta(File(sdk, "build-tools"), Regex("""\d+\.\d+\.\d+"""))
                ?: throw GradleException("El Android SDK en $sdk no tiene build-tools.")
        val plataforma = versionMasAlta(File(sdk, "platforms"), Regex("""android-\d+"""))
        classpath = files(File(buildTools, "lib/d8.jar"))
        val argumentos =
            mutableListOf("--release", "--min-api", "29", "--output", salida.get().asFile.absolutePath)
        if (plataforma != null) argumentos += listOf("--lib", File(plataforma, "android.jar").absolutePath)
        argumentos += clases.get().asFile.absolutePath
        argumentos += dependencias.get().files.map { it.absolutePath }
        args = argumentos
        logger.lifecycle("d8: ${buildTools.name}, plataforma: ${plataforma?.name ?: "sin android.jar"}")
    }
    mainClass.set("com.android.tools.r8.D8")

    doLast {
        val jar = salida.get().asFile
        val tieneDex = ZipFile(jar).use { zip -> zip.getEntry("classes.dex") != null }
        if (!tieneDex) throw GradleException("$jar no tiene classes.dex")
        logger.lifecycle("Agente listo: ${jar.relativeTo(rootDir)} (${jar.length() / 1024} KB)")
    }
}
