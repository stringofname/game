pipeline {
    agent any

    options {
        disableConcurrentBuilds()
        skipDefaultCheckout()
        timestamps()
    }

    parameters {
        booleanParam(
            name: 'RUN_UNITY_VALIDATION',
            defaultValue: false,
            description: 'Run Unity Editor batchmode validation when a Jenkins node has Unity installed.'
        )
        string(
            name: 'UNITY_EDITOR_PATH',
            defaultValue: '',
            description: 'Full path to Unity Editor executable. Example: C:\\Program Files\\Unity\\Hub\\Editor\\2022.3.0f1\\Editor\\Unity.exe'
        )
    }

    stages {
        stage('Checkout') {
            steps {
                checkout scm
            }
        }

        stage('Check Assets') {
            steps {
                script {
                    if (isUnix()) {
                        sh '''
                            python3 --version
                            python3 tools/check_unity_assets.py Assets AndroidAdaptedProject/Assets
                        '''
                    } else {
                        powershell '''
                            python --version
                            python tools/check_unity_assets.py Assets AndroidAdaptedProject\\Assets
                        '''
                    }
                }
            }
        }

        stage('Unity Validation') {
            when {
                expression {
                    params.RUN_UNITY_VALIDATION && params.UNITY_EDITOR_PATH?.trim()
                }
            }
            steps {
                script {
                    if (isUnix()) {
                        sh '''
                            mkdir -p build
                            "$UNITY_EDITOR_PATH" -batchmode -nographics -quit -projectPath "$WORKSPACE" -logFile build/unity-validation.log
                        '''
                    } else {
                        powershell '''
                            New-Item -ItemType Directory -Force -Path build | Out-Null
                            & "$env:UNITY_EDITOR_PATH" -batchmode -nographics -quit -projectPath "$env:WORKSPACE" -logFile build\\unity-validation.log
                            if ($LASTEXITCODE -ne 0) {
                                exit $LASTEXITCODE
                            }
                        '''
                    }
                }
            }
            post {
                always {
                    archiveArtifacts artifacts: 'build/unity-validation.log', allowEmptyArchive: true
                }
            }
        }
    }
}
