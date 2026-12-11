pipeline {
    agent { label 'windows-dotnet' }
    options { timestamps(); timeout(time: 20, unit: 'MINUTES'); disableConcurrentBuilds() }
    stages {
        stage('Build, AI quality, tests and local deployment') {
            steps {
                powershell '.\\scripts\\advanced-pipeline.ps1 -PythonExe python'
            }
        }
    }
    post {
        always {
            archiveArtifacts artifacts: 'artifacts/advanced/**,verification-results.json', allowEmptyArchive: true
        }
    }
}
