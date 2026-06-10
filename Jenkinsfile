pipeline {
    agent any

    options {
        disableConcurrentBuilds()
        skipDefaultCheckout()
        timestamps()
    }

    parameters {
        string(name: 'BRANCH', defaultValue: 'main', description: 'Branch to build. In a multibranch job, Jenkins SCM configuration may control the actual checkout.')
        string(name: 'BUILD_TARGET', defaultValue: 'StandaloneWindows64', description: 'Unity BuildTarget, for example StandaloneWindows64 or Android.')
        string(name: 'VERSION', defaultValue: '0.1.0', description: 'Game version written into PlayerSettings and artifact name.')
        string(name: 'BUILD_NUMBER', defaultValue: 'local', description: 'Build number passed to the Unity build command.')
        string(name: 'UNITY_PATH', defaultValue: '', description: 'Full path to Unity executable. Example: C:\\Program Files\\Unity\\Hub\\Editor\\2022.3.62f3\\Editor\\Unity.exe')
        string(name: 'OUTPUT_PATH', defaultValue: 'build/output', description: 'Build output file or directory.')
        booleanParam(name: 'DEVELOPMENT_BUILD', defaultValue: false, description: 'Enable Unity Development Build.')
        booleanParam(name: 'RUN_UNITY_BUILD', defaultValue: false, description: 'Run Unity batchmode validation and build. Keep false on nodes without Unity.')
    }

    environment {
        UNITY_VALIDATION_LOG = 'BuildReports/unity_asset_validation.log'
        UNITY_BUILD_LOG = 'BuildReports/unity_batchmode.log'
    }

    stages {
        stage('Checkout') {
            steps {
                echo "Requested branch parameter: ${params.BRANCH}"
                checkout scm
            }
        }

        stage('Python Precheck') {
            steps {
                script {
                    if (isUnix()) {
                        sh '''
                            python3 --version
                            python3 tools/check_unity_project.py --project-root . --max-file-mb 50
                        '''
                    } else {
                        powershell '''
                            python --version
                            python tools\\check_unity_project.py --project-root . --max-file-mb 50
                        '''
                    }
                }
            }
        }

        stage('Unity Asset Validation') {
            when {
                expression { return params.RUN_UNITY_BUILD }
            }
            steps {
                script {
                    if (isUnix()) {
                        sh '''
                            test -n "$UNITY_PATH"
                            test -x "$UNITY_PATH"
                            mkdir -p BuildReports
                            "$UNITY_PATH" -batchmode -nographics -quit \
                                -projectPath "$WORKSPACE" \
                                -executeMethod BuildCommand.ValidateOnly \
                                -logFile "$WORKSPACE/$UNITY_VALIDATION_LOG"
                        '''
                    } else {
                        powershell '''
                            if (-not $env:UNITY_PATH -or -not (Test-Path $env:UNITY_PATH)) {
                                throw "UNITY_PATH is empty or does not exist: $env:UNITY_PATH"
                            }
                            New-Item -ItemType Directory -Force -Path BuildReports | Out-Null
                            & "$env:UNITY_PATH" -batchmode -nographics -quit `
                                -projectPath "$env:WORKSPACE" `
                                -executeMethod BuildCommand.ValidateOnly `
                                -logFile "$env:WORKSPACE\\$env:UNITY_VALIDATION_LOG"
                            if ($LASTEXITCODE -ne 0) {
                                exit $LASTEXITCODE
                            }
                        '''
                    }
                }
            }
        }

        stage('Unity Batchmode Build') {
            when {
                expression { return params.RUN_UNITY_BUILD }
            }
            steps {
                script {
                    catchError(buildResult: 'FAILURE', stageResult: 'FAILURE') {
                        if (isUnix()) {
                            sh """
                                mkdir -p BuildReports
                                "${params.UNITY_PATH}" -batchmode -nographics -quit \\
                                    -projectPath "\$WORKSPACE" \\
                                    -executeMethod BuildCommand.PerformBuild \\
                                    -logFile "\$WORKSPACE/${env.UNITY_BUILD_LOG}" \\
                                    -buildTarget "${params.BUILD_TARGET}" \\
                                    -outputPath "${params.OUTPUT_PATH}" \\
                                    -version "${params.VERSION}" \\
                                    -buildNumber "${params.BUILD_NUMBER}" \\
                                    -developmentBuild "${params.DEVELOPMENT_BUILD}"
                            """
                        } else {
                            powershell """
                                New-Item -ItemType Directory -Force -Path BuildReports | Out-Null
                                & "\$env:UNITY_PATH" -batchmode -nographics -quit `
                                    -projectPath "\$env:WORKSPACE" `
                                    -executeMethod BuildCommand.PerformBuild `
                                    -logFile "\$env:WORKSPACE\\${env.UNITY_BUILD_LOG}" `
                                    -buildTarget "${params.BUILD_TARGET}" `
                                    -outputPath "${params.OUTPUT_PATH}" `
                                    -version "${params.VERSION}" `
                                    -buildNumber "${params.BUILD_NUMBER}" `
                                    -developmentBuild "${params.DEVELOPMENT_BUILD}"
                                if (\$LASTEXITCODE -ne 0) {
                                    exit \$LASTEXITCODE
                                }
                            """
                        }
                    }
                }
            }
        }

        stage('Parse Unity Log') {
            when {
                expression { return params.RUN_UNITY_BUILD }
            }
            steps {
                script {
                    catchError(buildResult: 'FAILURE', stageResult: 'FAILURE') {
                        if (isUnix()) {
                            sh '''
                                python3 tools/parse_unity_log.py --project-root . --log "$UNITY_BUILD_LOG"
                            '''
                        } else {
                            powershell '''
                                python tools\\parse_unity_log.py --project-root . --log "$env:UNITY_BUILD_LOG"
                            '''
                        }
                    }
                }
            }
        }

        stage('Verify Build Artifact') {
            when {
                expression { return params.RUN_UNITY_BUILD }
            }
            steps {
                script {
                    catchError(buildResult: 'FAILURE', stageResult: 'FAILURE') {
                        if (isUnix()) {
                            sh """
                                python3 tools/verify_build_output.py --project-root . \\
                                    --artifact "${params.OUTPUT_PATH}" \\
                                    --version "${params.VERSION}" \\
                                    --build-number "${params.BUILD_NUMBER}" \\
                                    --min-size-mb 1
                            """
                        } else {
                            powershell """
                                python tools\\verify_build_output.py --project-root . `
                                    --artifact "${params.OUTPUT_PATH}" `
                                    --version "${params.VERSION}" `
                                    --build-number "${params.BUILD_NUMBER}" `
                                    --min-size-mb 1
                            """
                        }
                    }
                }
            }
        }

        stage('Archive Reports and Artifacts') {
            steps {
                archiveArtifacts artifacts: 'BuildReports/**/*, build/**/*', allowEmptyArchive: true
            }
        }
    }

    post {
        always {
            archiveArtifacts artifacts: 'BuildReports/**/*, build/**/*', allowEmptyArchive: true
        }
    }
}
